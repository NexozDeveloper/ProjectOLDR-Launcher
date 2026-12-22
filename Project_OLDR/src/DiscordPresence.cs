using System;
using System.Diagnostics;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace ProjectOLDR
{
    public static class DiscordPresence
    {
        private static readonly object Gate = new object();
        private static CancellationTokenSource cts;
        private static Task worker;
        private static string details = "Viewing ProjectOLDR-Launcher";
        private static string state = "Browsing Library";
        private static int version;
        private static long startedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public static bool Configured
        {
            get { return !string.IsNullOrWhiteSpace(ConfigLoader.Get("DiscordClientId")); }
        }

        public static void Start()
        {
            lock (Gate)
            {
                if (!Configured) return;
                if (worker != null && !worker.IsCompleted) return;
                cts = new CancellationTokenSource();
                CancellationToken token = cts.Token;
                worker = Task.Run(() => RunAsync(token));
            }
        }

        public static void Stop()
        {
            Task toWait;
            lock (Gate)
            {
                if (cts == null) return;
                cts.Cancel();
                toWait = worker;
                cts = null;
                worker = null;
            }

            try
            {
                if (toWait != null) toWait.Wait(1500);
            }
            catch
            {
            }
        }

        public static void Update(string newDetails, string newState)
        {
            lock (Gate)
            {
                details = newDetails;
                state = newState;
                version++;
            }
        }

        private static async Task RunAsync(CancellationToken token)
        {
            string clientId = ConfigLoader.Get("DiscordClientId").Trim();
            NamedPipeClientStream pipe = null;
            int sentVersion = -1;

            try
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        if (pipe == null || !pipe.IsConnected)
                        {
                            if (pipe != null) pipe.Dispose();
                            pipe = await ConnectAsync(clientId, token);
                            sentVersion = -1;
                            if (pipe == null)
                            {
                                await Task.Delay(10000, token);
                                continue;
                            }
                        }

                        string currentDetails;
                        string currentState;
                        int currentVersion;
                        lock (Gate)
                        {
                            currentDetails = details;
                            currentState = state;
                            currentVersion = version;
                        }

                        if (currentVersion != sentVersion)
                        {
                            await SendAsync(pipe, 1, BuildActivity(currentDetails, currentState), token);
                            await ReadFrameAsync(pipe, token);
                            sentVersion = currentVersion;
                        }

                        await Task.Delay(1000, token);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch
                    {
                        if (pipe != null)
                        {
                            pipe.Dispose();
                            pipe = null;
                        }
                        await Task.Delay(5000, token);
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (pipe != null)
                {
                    try
                    {
                        if (pipe.IsConnected)
                        {
                            using (CancellationTokenSource quick = new CancellationTokenSource(800))
                            {
                                await SendAsync(pipe, 1, BuildClear(), quick.Token);
                            }
                        }
                    }
                    catch
                    {
                    }
                    pipe.Dispose();
                }
            }
        }

        private static async Task<NamedPipeClientStream> ConnectAsync(string clientId, CancellationToken token)
        {
            for (int i = 0; i < 10; i++)
            {
                NamedPipeClientStream pipe = new NamedPipeClientStream(".", "discord-ipc-" + i, PipeDirection.InOut, PipeOptions.Asynchronous);
                try
                {
                    await pipe.ConnectAsync(400, token);
                    JObject hello = new JObject { ["v"] = 1, ["client_id"] = clientId };
                    await SendAsync(pipe, 0, hello.ToString(Newtonsoft.Json.Formatting.None), token);
                    JObject reply = await ReadFrameAsync(pipe, token);
                    if (reply != null && (string)reply["evt"] == "READY") return pipe;
                }
                catch (OperationCanceledException)
                {
                    pipe.Dispose();
                    throw;
                }
                catch
                {
                }
                pipe.Dispose();
            }
            return null;
        }

        private static async Task SendAsync(NamedPipeClientStream pipe, int opcode, string json, CancellationToken token)
        {
            byte[] payload = Encoding.UTF8.GetBytes(json);
            byte[] buffer = new byte[8 + payload.Length];
            BitConverter.GetBytes(opcode).CopyTo(buffer, 0);
            BitConverter.GetBytes(payload.Length).CopyTo(buffer, 4);
            payload.CopyTo(buffer, 8);
            await pipe.WriteAsync(buffer, 0, buffer.Length, token);
            await pipe.FlushAsync(token);
        }

        private static async Task<JObject> ReadFrameAsync(NamedPipeClientStream pipe, CancellationToken token)
        {
            using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                timeout.CancelAfter(3000);
                try
                {
                    byte[] header = new byte[8];
                    await ReadExactAsync(pipe, header, timeout.Token);
                    int length = BitConverter.ToInt32(header, 4);
                    if (length < 0 || length > 65536) return null;

                    byte[] body = new byte[length];
                    await ReadExactAsync(pipe, body, timeout.Token);
                    return JObject.Parse(Encoding.UTF8.GetString(body));
                }
                catch (OperationCanceledException)
                {
                    if (token.IsCancellationRequested) throw;
                    return null;
                }
            }
        }

        private static async Task ReadExactAsync(NamedPipeClientStream pipe, byte[] buffer, CancellationToken token)
        {
            int offset = 0;
            while (offset < buffer.Length)
            {
                int read = await pipe.ReadAsync(buffer, offset, buffer.Length - offset, token);
                if (read <= 0) throw new System.IO.EndOfStreamException();
                offset += read;
            }
        }

        private static string Clip(string text, int max)
        {
            if (text == null) return "";
            return text.Length <= max ? text : text.Substring(0, max);
        }

        private static string ConfigOr(string key, string fallback)
        {
            string value = ConfigLoader.Get(key);
            return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
        }

        private static string BuildActivity(string activityDetails, string activityState)
        {
            JArray buttons = new JArray();
            buttons.Add(new JObject
            {
                ["label"] = "Download ProjectOLDR-Launcher",
                ["url"] = ConfigOr("DownloadUrl", "https://github.com/NexozDeveloper/ProjectOLDR-Launcher/releases/latest")
            });

            string invite = ConfigLoader.Get("DiscordInvite").Trim();
            if (invite.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                buttons.Add(new JObject { ["label"] = "Join our Discord", ["url"] = invite });
            }

            JObject activity = new JObject
            {
                ["details"] = Clip(activityDetails, 120),
                ["state"] = Clip(activityState, 120),
                ["timestamps"] = new JObject { ["start"] = startedAt },
                ["assets"] = new JObject
                {
                    ["large_image"] = ConfigOr("DiscordLargeImage", "launcher"),
                    ["large_text"] = "ProjectOLDR-Launcher"
                },
                ["buttons"] = buttons
            };

            return Frame(activity);
        }

        private static string BuildClear()
        {
            return Frame(JValue.CreateNull());
        }

        private static string Frame(JToken activity)
        {
            JObject payload = new JObject
            {
                ["cmd"] = "SET_ACTIVITY",
                ["args"] = new JObject
                {
                    ["pid"] = Process.GetCurrentProcess().Id,
                    ["activity"] = activity
                },
                ["nonce"] = Guid.NewGuid().ToString()
            };
            return payload.ToString(Newtonsoft.Json.Formatting.None);
        }
    }
}
