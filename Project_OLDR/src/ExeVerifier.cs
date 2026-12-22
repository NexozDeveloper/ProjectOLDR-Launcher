using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ProjectOLDR
{
    public sealed class ExeCheckResult
    {
        public bool Ok;
        public string Message = "";
        public List<string> Executables = new List<string>();
    }

    public static class ExeVerifier
    {
        public static string ValidateName(string name)
        {
            string value = (name ?? "").Trim();
            if (value.Length == 0) return null;
            if (value.Length > 100) return "The executable name is too long.";
            if (value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || value.Contains("/") || value.Contains("\\"))
                return "Use only the file name, for example Game.exe, without a folder path.";
            if (!value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                return "The executable name must end with .exe.";
            if (value.Length <= 4) return "Enter a real executable name before .exe.";
            return null;
        }

        private static string FileNameOf(string entry)
        {
            string value = (entry ?? "").Replace('\\', '/');
            int slash = value.LastIndexOf('/');
            return slash >= 0 ? value.Substring(slash + 1) : value;
        }

        public static async Task<ExeCheckResult> VerifyAsync(string downloadUrl, string exeName, string archivePassword, IProgress<string> status, CancellationToken token)
        {
            ExeCheckResult result = new ExeCheckResult();

            string error = ValidateName(exeName);
            if (error != null)
            {
                result.Message = error;
                return result;
            }

            string wanted = (exeName ?? "").Trim();
            if (wanted.Length == 0)
            {
                result.Ok = true;
                result.Message = "No executable name set.";
                return result;
            }

            string url;
            try
            {
                url = VersionManager.NormalizeDownloadUrl(downloadUrl);
            }
            catch (Exception ex)
            {
                result.Message = ex.Message;
                return result;
            }

            string extension = VersionManager.GetExtension(url).ToLowerInvariant();
            List<string> entries;
            try
            {
                if (extension == ".zip")
                {
                    entries = await ListZipAsync(url, status, token);
                }
                else if (extension == ".rar" || extension == ".7z")
                {
                    entries = await ListWithArchiverAsync(url, archivePassword, status, token);
                }
                else
                {
                    status?.Report("Checking the download link...");
                    await CheckReachableAsync(url, token);
                    entries = new List<string> { wanted };
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                result.Message = "Could not check the download: " + ex.Message;
                return result;
            }

            result.Executables = entries
                .Select(FileNameOf)
                .Where(n => n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .Take(8)
                .ToList();

            bool found = entries.Any(e => string.Equals(FileNameOf(e), wanted, StringComparison.OrdinalIgnoreCase));
            if (found)
            {
                result.Ok = true;
                result.Message = "'" + wanted + "' was found in the download.";
            }
            else
            {
                result.Message = "'" + wanted + "' was not found in the download. " +
                    (result.Executables.Count > 0
                        ? "Executables inside: " + string.Join(", ", result.Executables) + "."
                        : "The download contains no .exe file.");
            }
            return result;
        }

        private static async Task CheckReachableAsync(string url, CancellationToken token)
        {
            using (HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) })
            {
                client.DefaultRequestHeaders.UserAgent.ParseAdd("ProjectOLDR-Launcher/1.0");
                using (HttpResponseMessage response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token))
                {
                    response.EnsureSuccessStatusCode();
                }
            }
        }

        private static async Task<List<string>> ListZipAsync(string url, IProgress<string> status, CancellationToken token)
        {
            status?.Report("Reading the archive index...");
            try
            {
                return await Task.Run(() => ListZipRemote(url, token), token);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                string temp = await DownloadToTempAsync(url, ".zip", status, token);
                try
                {
                    status?.Report("Reading the archive content...");
                    using (ZipArchive archive = ZipFile.OpenRead(temp))
                    {
                        return archive.Entries.Select(e => e.FullName).ToList();
                    }
                }
                finally
                {
                    TryDelete(temp);
                }
            }
        }

        private static List<string> ListZipRemote(string url, CancellationToken token)
        {
            using (HttpRangeStream stream = HttpRangeStream.Open(url, token))
            using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Read, false))
            {
                return archive.Entries.Select(e => e.FullName).ToList();
            }
        }

        private static async Task<List<string>> ListWithArchiverAsync(string url, string password, IProgress<string> status, CancellationToken token)
        {
            bool isSevenZip;
            string binary = VersionManager.LocateArchiver(out isSevenZip);
            if (string.IsNullOrEmpty(binary)) throw new Exception("Install 7-Zip to check .rar and .7z downloads.");

            if (!isSevenZip)
            {
                string folder = Path.GetDirectoryName(binary);
                string alternative = new[] { Path.Combine(folder, "UnRAR.exe"), Path.Combine(folder, "Rar.exe") }.FirstOrDefault(File.Exists);
                if (alternative == null) throw new Exception("Install 7-Zip to check .rar and .7z downloads.");
                binary = alternative;
            }

            string temp = await DownloadToTempAsync(url, VersionManager.GetExtension(url), status, token);
            try
            {
                status?.Report("Reading the archive content...");
                string passwordArgument = string.IsNullOrWhiteSpace(password) ? "" : "-p\"" + password + "\" ";
                string arguments = isSevenZip
                    ? "l -slt -ba -y " + passwordArgument + "\"" + temp + "\""
                    : "lb -y " + passwordArgument + "\"" + temp + "\"";

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = binary,
                    Arguments = arguments,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8
                };

                using (Process process = Process.Start(psi))
                {
                    if (process == null) throw new Exception("Could not start the archive tool.");
                    process.StandardInput.Close();
                    Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                    Task<string> errorTask = process.StandardError.ReadToEndAsync();

                    using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
                    {
                        timeout.CancelAfter(TimeSpan.FromMinutes(2));
                        try
                        {
                            await process.WaitForExitAsync(timeout.Token);
                        }
                        catch (OperationCanceledException)
                        {
                            try
                            {
                                process.Kill(true);
                            }
                            catch
                            {
                            }
                            if (token.IsCancellationRequested) throw;
                            throw new Exception("Reading the archive took too long.");
                        }
                    }

                    string output = await outputTask;
                    string errorText = await errorTask;
                    if (process.ExitCode != 0 && process.ExitCode != 1)
                    {
                        throw new Exception("The archive could not be read. Check the archive password. " + errorText.Trim());
                    }

                    List<string> entries = new List<string>();
                    foreach (string rawLine in output.Split('\n'))
                    {
                        string line = rawLine.TrimEnd('\r');
                        if (isSevenZip)
                        {
                            if (line.StartsWith("Path = ", StringComparison.Ordinal)) entries.Add(line.Substring(7));
                        }
                        else if (line.Length > 0)
                        {
                            entries.Add(line);
                        }
                    }
                    return entries;
                }
            }
            finally
            {
                TryDelete(temp);
            }
        }

        private static async Task<string> DownloadToTempAsync(string url, string extension, IProgress<string> status, CancellationToken token)
        {
            string directory = Path.Combine(Path.GetTempPath(), "ProjectOLDRVerify");
            Directory.CreateDirectory(directory);
            string file = Path.Combine(directory, Guid.NewGuid().ToString("N").Substring(0, 10) + extension);

            try
            {
                using (HttpClient client = new HttpClient { Timeout = Timeout.InfiniteTimeSpan })
                {
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("ProjectOLDR-Launcher/1.0");
                    using (HttpResponseMessage response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token))
                    {
                        response.EnsureSuccessStatusCode();
                        long? total = response.Content.Headers.ContentLength;
                        using (Stream source = await response.Content.ReadAsStreamAsync(token))
                        using (FileStream destination = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true))
                        {
                            byte[] buffer = new byte[81920];
                            long downloaded = 0;
                            int lastPercent = -1;
                            int read;
                            while ((read = await source.ReadAsync(buffer, 0, buffer.Length, token)) > 0)
                            {
                                await destination.WriteAsync(buffer, 0, read, token);
                                downloaded += read;
                                if (total.HasValue && total.Value > 0)
                                {
                                    int percent = (int)Math.Min(100, downloaded * 100 / total.Value);
                                    if (percent != lastPercent)
                                    {
                                        lastPercent = percent;
                                        status?.Report("Downloading the archive to check it... " + percent + "%");
                                    }
                                }
                            }
                        }
                    }
                }
                return file;
            }
            catch
            {
                TryDelete(file);
                throw;
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch
            {
            }
        }
    }

    internal sealed class HttpRangeStream : Stream
    {
        private const int BlockSize = 262144;
        private const long TailSize = 1048576;
        private static readonly HttpClient Shared = CreateClient();

        private readonly string url;
        private readonly CancellationToken token;
        private readonly long length;
        private long position;
        private byte[] block = new byte[0];
        private long blockStart = -1;
        private byte[] tail;
        private long tailStart;

        private static HttpClient CreateClient()
        {
            HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("ProjectOLDR-Launcher/1.0");
            return client;
        }

        private HttpRangeStream(string url, long length, CancellationToken token)
        {
            this.url = url;
            this.length = length;
            this.token = token;
        }

        public static HttpRangeStream Open(string url, CancellationToken token)
        {
            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.Range = new RangeHeaderValue(0, 0);
                using (HttpResponseMessage response = Shared.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).GetAwaiter().GetResult())
                {
                    if (response.StatusCode != HttpStatusCode.PartialContent)
                        throw new NotSupportedException("The host does not allow partial downloads.");

                    long? total = response.Content.Headers.ContentRange == null ? null : response.Content.Headers.ContentRange.Length;
                    if (!total.HasValue || total.Value <= 0)
                        throw new NotSupportedException("The host did not report the file size.");

                    return new HttpRangeStream(url, total.Value, token);
                }
            }
        }

        private byte[] Fetch(long start, long endInclusive)
        {
            using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, url))
            {
                request.Headers.Range = new RangeHeaderValue(start, endInclusive);
                using (HttpResponseMessage response = Shared.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).GetAwaiter().GetResult())
                {
                    if (response.StatusCode != HttpStatusCode.PartialContent)
                        throw new IOException("The host stopped allowing partial downloads.");
                    return response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();
                }
            }
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (count <= 0 || position >= length) return 0;
            token.ThrowIfCancellationRequested();

            int want = (int)Math.Min(count, length - position);
            long tailBegin = Math.Max(0, length - TailSize);

            if (position >= tailBegin)
            {
                if (tail == null)
                {
                    tail = Fetch(tailBegin, length - 1);
                    tailStart = tailBegin;
                }

                int available = (int)Math.Min(want, tailStart + tail.Length - position);
                if (available <= 0) return 0;
                Buffer.BlockCopy(tail, (int)(position - tailStart), buffer, offset, available);
                position += available;
                return available;
            }

            if (blockStart < 0 || position < blockStart || position >= blockStart + block.Length)
            {
                long end = Math.Min(length - 1, position + Math.Max(BlockSize, want) - 1);
                block = Fetch(position, end);
                blockStart = position;
            }

            int copied = (int)Math.Min(want, blockStart + block.Length - position);
            if (copied <= 0) return 0;
            Buffer.BlockCopy(block, (int)(position - blockStart), buffer, offset, copied);
            position += copied;
            return copied;
        }

        public override bool CanRead
        {
            get { return true; }
        }

        public override bool CanSeek
        {
            get { return true; }
        }

        public override bool CanWrite
        {
            get { return false; }
        }

        public override long Length
        {
            get { return length; }
        }

        public override long Position
        {
            get { return position; }
            set { position = Math.Max(0, Math.Min(length, value)); }
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            long target = origin == SeekOrigin.Begin ? offset : origin == SeekOrigin.Current ? position + offset : length + offset;
            Position = target;
            return position;
        }

        public override void Flush()
        {
        }

        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }
    }
}
