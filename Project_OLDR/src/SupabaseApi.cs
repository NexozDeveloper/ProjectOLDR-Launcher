using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ProjectOLDR
{
    public sealed class ApiResult
    {
        public bool Success { get; private set; }
        public string Message { get; private set; }
        public string Data { get; private set; }

        public static ApiResult Ok(string message = "", string data = "")
        {
            return new ApiResult { Success = true, Message = message, Data = data };
        }

        public static ApiResult Fail(string message)
        {
            return new ApiResult { Success = false, Message = message, Data = "" };
        }
    }

    public static class SupabaseApi
    {
        private static readonly HttpClient Client = CreateClient();
        private static readonly HttpClient StatusClient = new HttpClient();
        private static readonly string ClientId = LoadClientId();

        private static HttpClient CreateClient()
        {
            string url = ConfigLoader.Get("SupabaseUrl").TrimEnd('/') + "/";
            string key = ConfigLoader.Get("SupabaseKey");
            var client = new HttpClient { BaseAddress = new Uri(url) };
            client.DefaultRequestHeaders.Add("apikey", key);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            return client;
        }

        public static async Task<ApiResult> RegisterAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || username.Length > 32)
                return ApiResult.Fail("Username must be between 1 and 32 characters.");

            if (string.IsNullOrEmpty(password) || password.Length < 6 || password.Length > 128)
                return ApiResult.Fail("Password must contain between 6 and 128 characters.");

            var payload = new
            {
                p_username = username.Trim(),
                p_password = password,
                p_client_id = ClientId
            };

            return await CallRpcAsync("register_launcher_user", payload);
        }

        public static async Task<ApiResult> LoginAsync(string username, string password)
        {
            var payload = new
            {
                p_username = username.Trim(),
                p_password = password
            };

            return await CallRpcAsync("authenticate_launcher_user", payload);
        }

        public static async Task<ApiResult> ValidateAdminAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                return ApiResult.Fail("Credentials required.");

            return await CallRpcAsync("authenticate_launcher_user", new
            {
                p_username = username.Trim(),
                p_password = password
            });
        }

        public static async Task<VersionFetchResult> GetVersionsAsync()
        {
            try
            {
                string url = "rest/v1/launcher_versions?select=*&is_active=eq.true&order=sort_order.asc,created_at.asc";
                using (HttpResponseMessage response = await Client.GetAsync(url))
                {
                    string body = await response.Content.ReadAsStringAsync();
                    if (response.IsSuccessStatusCode)
                    {
                        List<GameVersion> versions = JsonConvert.DeserializeObject<List<GameVersion>>(body) ?? new List<GameVersion>();
                        return VersionFetchResult.Ok(versions);
                    }

                    bool setup = body.IndexOf("PGRST205", StringComparison.OrdinalIgnoreCase) >= 0;
                    return VersionFetchResult.Fail(ParseError(body, (int)response.StatusCode), setup);
                }
            }
            catch (HttpRequestException)
            {
                return VersionFetchResult.Fail("Connection failed. Check your network.");
            }
            catch (Exception ex)
            {
                return VersionFetchResult.Fail("Could not load versions: " + ex.Message);
            }
        }

        private const string SetupHint = "The database needs the latest supabase_admin_update.sql. Run it once in the Supabase SQL editor.";
        private const string OldrSetupHint = "The database needs supabase_oldr_update.sql. Run it once in the Supabase SQL editor.";

        private static ApiResult WithOldrSetupHint(ApiResult result)
        {
            if (result.Success) return result;
            if (result.Message != null && result.Message.IndexOf("Could not find the function", StringComparison.OrdinalIgnoreCase) >= 0)
                return ApiResult.Fail(OldrSetupHint);
            return result;
        }

        private static ApiResult WithSetupHint(ApiResult result)
        {
            if (result.Success) return result;
            if (result.Message != null && result.Message.IndexOf("Could not find the function", StringComparison.OrdinalIgnoreCase) >= 0)
                return ApiResult.Fail(SetupHint);
            return result;
        }

        public static async Task<ApiResult> SaveVersionAsync(AdminSession session, GameVersion version)
        {
            string id = string.IsNullOrWhiteSpace(version.Id) ? null : version.Id.Trim();
            string image = version.ImageData == null ? "" : version.ImageData;
            return WithSetupHint(await CallRpcAsync("admin_save_version", new
            {
                p_username = session.Username,
                p_password = session.Password,
                p_id = id,
                p_name = version.Name.Trim(),
                p_version_tag = version.VersionTag.Trim(),
                p_download_url = version.DownloadUrl.Trim(),
                p_file_name = version.FileName == null ? "" : version.FileName.Trim(),
                p_archive_password = version.ArchivePassword == null ? "" : version.ArchivePassword.Trim(),
                p_notes = version.Notes == null ? "" : version.Notes.Trim(),
                p_color_accent = string.IsNullOrWhiteSpace(version.ColorAccent) ? "#FFFFFF" : version.ColorAccent.Trim(),
                p_is_active = version.IsActive,
                p_sort_order = version.SortOrder,
                p_image_url = image,
                p_has_quality = version.HasQuality
            }));
        }

        private static readonly object OwnerLock = new object();
        private static HashSet<string> owners = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static DateTime ownersLoadedAt = DateTime.MinValue;

        public static bool IsOwner(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return false;
            lock (OwnerLock) return owners.Contains(username.Trim());
        }

        public static async Task RefreshOwnersAsync(bool force = false)
        {
            if (!force && (DateTime.UtcNow - ownersLoadedAt).TotalMinutes < 5) return;
            try
            {
                using (var response = await Client.GetAsync("rest/v1/launcher_owners?select=username"))
                {
                    if (!response.IsSuccessStatusCode) return;
                    JArray rows = JArray.Parse(await response.Content.ReadAsStringAsync());
                    HashSet<string> loaded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (JObject row in rows.OfType<JObject>())
                    {
                        string name = (string)row["username"];
                        if (!string.IsNullOrWhiteSpace(name)) loaded.Add(name.Trim());
                    }
                    lock (OwnerLock)
                    {
                        owners = loaded;
                        ownersLoadedAt = DateTime.UtcNow;
                    }
                }
            }
            catch
            {
            }
        }

        public static async Task<ApiResult> ChangePasswordAsync(string username, string currentPassword, string newPassword)
        {
            if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6 || newPassword.Length > 128)
                return ApiResult.Fail("The new password must contain between 6 and 128 characters.");

            ApiResult result = await CallRpcAsync("change_launcher_password", new
            {
                p_username = username.Trim(),
                p_old_password = currentPassword,
                p_new_password = newPassword
            });
            if (!result.Success && result.Message != null && result.Message.IndexOf("Could not find the function", StringComparison.OrdinalIgnoreCase) >= 0)
                return ApiResult.Fail("The database needs supabase_account_update.sql. Run it once in the Supabase SQL editor.");
            return result;
        }

        public static async Task TouchAccountAsync(string username, string password)
        {
            try
            {
                await CallRpcAsync("launcher_touch", new { p_username = username.Trim(), p_password = password });
            }
            catch
            {
            }
        }

        public static async Task<ApiResult> RemoveFriendAsync(string currentUsername, string otherUsername)
        {
            try
            {
                string me = Like(currentUsername);
                string other = Like(otherUsername);
                string url = $"rest/v1/friends?or=(and(sender.ilike.{me},receiver.ilike.{other}),and(sender.ilike.{other},receiver.ilike.{me}))";
                using (var response = await Client.DeleteAsync(url))
                {
                    if (response.IsSuccessStatusCode) return ApiResult.Ok("Friend removed.");
                    return ApiResult.Fail("Could not remove this friend.");
                }
            }
            catch (Exception ex)
            {
                return ApiResult.Fail(ex.Message);
            }
        }
        public static async Task<ApiResult> SaveAnnouncementAsync(AdminSession session, string title, string body)
        {
            return WithSetupHint(await CallRpcAsync("admin_save_announcement", new
            {
                p_username = session.Username,
                p_password = session.Password,
                p_title = title.Trim(),
                p_body = body.Trim()
            }));
        }

        public static async Task<ApiResult> DeleteAnnouncementAsync(AdminSession session, string id)
        {
            return WithSetupHint(await CallRpcAsync("admin_delete_announcement", new
            {
                p_username = session.Username,
                p_password = session.Password,
                p_id = id
            }));
        }

        public static async Task<ApiResult> CreatePollAsync(AdminSession session, string question, List<string> options)
        {
            return WithSetupHint(await CallRpcAsync("admin_create_poll", new
            {
                p_username = session.Username,
                p_password = session.Password,
                p_question = question.Trim(),
                p_options = options.ToArray()
            }));
        }

        public static async Task<ApiResult> DeletePollAsync(AdminSession session, string id)
        {
            return WithSetupHint(await CallRpcAsync("admin_delete_poll", new
            {
                p_username = session.Username,
                p_password = session.Password,
                p_id = id
            }));
        }

        public static async Task<ApiResult> EndPollAsync(AdminSession session, string id)
        {
            return WithOldrSetupHint(await CallRpcAsync("admin_end_poll", new
            {
                p_username = session.Username,
                p_password = session.Password,
                p_id = id
            }));
        }

        public static async Task<ApiResult> DeleteVersionAsync(AdminSession session, string id)
        {
            return await CallRpcAsync("admin_delete_version", new
            {
                p_username = session.Username,
                p_password = session.Password,
                p_id = id
            });
        }

        public static async Task<ApiResult> CheckDatabaseHealthAsync()
        {
            try
            {
                StatusClient.DefaultRequestHeaders.UserAgent.Clear();
                StatusClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0");
                using (var response = await StatusClient.GetAsync("https://status.supabase.com/api/v2/status.json"))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string body = await response.Content.ReadAsStringAsync();
                        JObject json = JObject.Parse(body);
                        string indicator = (string)json["status"]?["indicator"] ?? "none";
                        string description = (string)json["status"]?["description"] ?? "Operational";

                        if (indicator == "none")
                            return ApiResult.Ok("Supabase: Operational");

                        return ApiResult.Fail($"Supabase: {description}");
                    }
                }
            }
            catch
            {
            }

            try
            {
                using (var fallback = await Client.GetAsync("rest/v1/"))
                {
                    if (fallback.IsSuccessStatusCode)
                        return ApiResult.Ok("Supabase: Operational");
                }
            }
            catch
            {
            }

            return ApiResult.Fail("Supabase: Offline");
        }

        public static async Task UpdatePresenceAsync(string username)
        {
            try
            {
                var payload = new
                {
                    username = username.Trim(),
                    last_seen = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
                };

                string json = JsonConvert.SerializeObject(payload);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    var req = new HttpRequestMessage(HttpMethod.Post, "rest/v1/user_presence")
                    {
                        Content = content
                    };
                    req.Headers.Add("Prefer", "resolution=merge-duplicates");
                    await Client.SendAsync(req);
                }
            }
            catch
            {
            }
        }

        public static async Task RemovePresenceAsync(string username)
        {
            try
            {
                string url = $"rest/v1/user_presence?username=eq.{Uri.EscapeDataString(username.Trim())}";
                await Client.DeleteAsync(url);
            }
            catch
            {
            }
        }

        public static async Task<int> GetOnlinePlayersCountAsync()
        {
            try
            {
                string threshold = DateTime.UtcNow.AddSeconds(-8).ToString("yyyy-MM-ddTHH:mm:ssZ");
                string url = $"rest/v1/user_presence?last_seen=gte.{Uri.EscapeDataString(threshold)}";

                using (var response = await Client.GetAsync(url))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string body = await response.Content.ReadAsStringAsync();
                        JArray arr = JArray.Parse(body);
                        return Math.Max(1, arr.Count);
                    }
                }
            }
            catch
            {
            }
            return 1;
        }

        public static Task<ApiResult> JoinGameSessionAsync(string username, string password, string versionId)
        {
            return CallRpcAsync("launcher_join_game", new
            {
                p_username = username == null ? "" : username.Trim(),
                p_password = password ?? "",
                p_version_id = versionId ?? ""
            });
        }

        public static Task<ApiResult> LeaveGameSessionAsync(string username, string password, string versionId)
        {
            return CallRpcAsync("launcher_leave_game", new
            {
                p_username = username == null ? "" : username.Trim(),
                p_password = password ?? "",
                p_version_id = versionId ?? ""
            });
        }

        public static async Task<Dictionary<string, int>> GetGamePlayerCountsAsync()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string threshold = DateTime.UtcNow.AddSeconds(-25).ToString("yyyy-MM-ddTHH:mm:ssZ");
                string url = $"rest/v1/launcher_game_sessions?select=version_id&last_seen=gte.{Uri.EscapeDataString(threshold)}";
                using (var response = await Client.GetAsync(url))
                {
                    if (!response.IsSuccessStatusCode) return counts;
                    string body = await response.Content.ReadAsStringAsync();
                    JArray rows = JArray.Parse(body);
                    foreach (JObject row in rows.OfType<JObject>())
                    {
                        string id = (string)row["version_id"];
                        if (string.IsNullOrWhiteSpace(id)) continue;
                        id = id.Trim();
                        counts[id] = counts.ContainsKey(id) ? counts[id] + 1 : 1;
                    }
                }
            }
            catch
            {
            }
            return counts;
        }

        public static async Task<Dictionary<string, string>> GetFriendActivityAsync()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string threshold = DateTime.UtcNow.AddSeconds(-25).ToString("yyyy-MM-ddTHH:mm:ssZ");
                string url = $"rest/v1/launcher_game_sessions?select=username,version_id&last_seen=gte.{Uri.EscapeDataString(threshold)}";
                using (var response = await Client.GetAsync(url))
                {
                    if (!response.IsSuccessStatusCode) return map;
                    JArray rows = JArray.Parse(await response.Content.ReadAsStringAsync());
                    foreach (JObject row in rows.OfType<JObject>())
                    {
                        string user = (string)row["username"];
                        string id = (string)row["version_id"];
                        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(id)) continue;
                        map[user.Trim()] = id.Trim();
                    }
                }
            }
            catch
            {
            }
            return map;
        }

        public static async Task<bool> IsUserOnlineAsync(string username)
        {
            try
            {
                string threshold = DateTime.UtcNow.AddSeconds(-8).ToString("yyyy-MM-ddTHH:mm:ssZ");
                string url = $"rest/v1/user_presence?username=eq.{Uri.EscapeDataString(username)}&last_seen=gte.{Uri.EscapeDataString(threshold)}";
                using (var response = await Client.GetAsync(url))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string body = await response.Content.ReadAsStringAsync();
                        JArray arr = JArray.Parse(body);
                        return arr.Count > 0;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static async Task<bool> UserExistsAsync(string username)
        {
            string clean = username == null ? "" : username.Trim();
            if (clean.Length == 0) return false;

            try
            {
                string profileUrl = $"rest/v1/launcher_profiles?select=username&username=eq.{Uri.EscapeDataString(clean.ToLowerInvariant())}";
                using (var response = await Client.GetAsync(profileUrl))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string body = await response.Content.ReadAsStringAsync();
                        JArray arr = JArray.Parse(body);
                        if (arr.Count > 0) return true;
                    }
                }
            }
            catch
            {
            }

            try
            {
                string presenceUrl = $"rest/v1/user_presence?username=eq.{Uri.EscapeDataString(clean)}";
                using (var response = await Client.GetAsync(presenceUrl))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string body = await response.Content.ReadAsStringAsync();
                        JArray arr = JArray.Parse(body);
                        if (arr.Count > 0) return true;
                    }
                }
            }
            catch
            {
            }

            return false;
        }

        public static async Task<ApiResult> AddFriendAsync(string currentUsername, string targetUsername)
        {
            try
            {
                bool exists = await UserExistsAsync(targetUsername);
                if (!exists)
                    return ApiResult.Fail("This person doesn't exist in the database. Are you sure it's the real username?");

                string senderName = await CanonicalAsync(currentUsername);
                string receiverName = await CanonicalAsync(targetUsername);

                string checkUrl = $"rest/v1/friends?or=(and(sender.ilike.{Like(senderName)},receiver.ilike.{Like(receiverName)}),and(sender.ilike.{Like(receiverName)},receiver.ilike.{Like(senderName)}))";
                using (var checkResp = await Client.GetAsync(checkUrl))
                {
                    if (checkResp.IsSuccessStatusCode)
                    {
                        string checkBody = await checkResp.Content.ReadAsStringAsync();
                        JArray existing = JArray.Parse(checkBody);
                        if (existing.Count > 0)
                        {
                            string status = (string)existing[0]["status"];
                            if (status == "accepted")
                                return ApiResult.Fail("Already in your friends list.");
                            return ApiResult.Fail("A request is already pending.");
                        }
                    }
                }

                var record = new
                {
                    sender = senderName,
                    receiver = receiverName,
                    status = "pending"
                };

                string json = JsonConvert.SerializeObject(record);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                using (var response = await Client.PostAsync("rest/v1/friends", content))
                {
                    if (response.IsSuccessStatusCode)
                        return ApiResult.Ok("Friend request sent.");

                    string err = await response.Content.ReadAsStringAsync();
                    return ApiResult.Fail(ParseError(err, (int)response.StatusCode));
                }
            }
            catch (Exception ex)
            {
                return ApiResult.Fail(ex.Message);
            }
        }

        public static async Task<ApiResult> AcceptFriendAsync(string currentUsername, string senderUsername)
        {
            try
            {
                string url = $"rest/v1/friends?sender=ilike.{Like(senderUsername)}&receiver=ilike.{Like(currentUsername)}";
                var update = new { status = "accepted" };
                string json = JsonConvert.SerializeObject(update);

                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                {
                    var req = new HttpRequestMessage(new HttpMethod("PATCH"), url) { Content = content };
                    using (var response = await Client.SendAsync(req))
                    {
                        if (response.IsSuccessStatusCode)
                            return ApiResult.Ok("Request accepted.");
                        return ApiResult.Fail("Failed to accept request.");
                    }
                }
            }
            catch (Exception ex)
            {
                return ApiResult.Fail(ex.Message);
            }
        }

        public static async Task<ApiResult> DeclineFriendAsync(string currentUsername, string senderUsername)
        {
            try
            {
                string url = $"rest/v1/friends?sender=ilike.{Like(senderUsername)}&receiver=ilike.{Like(currentUsername)}";
                using (var response = await Client.DeleteAsync(url))
                {
                    if (response.IsSuccessStatusCode)
                        return ApiResult.Ok("Request declined.");
                    return ApiResult.Fail("Failed to decline request.");
                }
            }
            catch (Exception ex)
            {
                return ApiResult.Fail(ex.Message);
            }
        }

        public static async Task<ApiResult> CancelFriendRequestAsync(string currentUsername, string targetUsername)
        {
            try
            {
                string url = $"rest/v1/friends?sender=ilike.{Like(currentUsername)}&receiver=ilike.{Like(targetUsername)}&status=eq.pending";
                using (var response = await Client.DeleteAsync(url))
                {
                    if (response.IsSuccessStatusCode) return ApiResult.Ok("Request canceled.");
                    return ApiResult.Fail("Could not cancel this request.");
                }
            }
            catch (Exception ex)
            {
                return ApiResult.Fail(ex.Message);
            }
        }

        public static async Task<ApiResult> GetFriendsDataAsync(string currentUsername)
        {
            try
            {
                string url = $"rest/v1/friends?or=(sender.ilike.{Like(currentUsername)},receiver.ilike.{Like(currentUsername)})";
                using (var response = await Client.GetAsync(url))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string body = await response.Content.ReadAsStringAsync();
                        return ApiResult.Ok("Success", body);
                    }
                }
            }
            catch (Exception ex)
            {
                return ApiResult.Fail(ex.Message);
            }
            return ApiResult.Fail("Failed to fetch friends data.");
        }

        public static async Task<HashSet<string>> GetOnlineUsernamesAsync()
        {
            HashSet<string> result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string threshold = DateTime.UtcNow.AddSeconds(-12).ToString("yyyy-MM-ddTHH:mm:ssZ");
                string url = $"rest/v1/user_presence?select=username&last_seen=gte.{Uri.EscapeDataString(threshold)}";
                using (var response = await Client.GetAsync(url))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string body = await response.Content.ReadAsStringAsync();
                        JArray arr = JArray.Parse(body);
                        foreach (JObject row in arr.OfType<JObject>())
                        {
                            string name = (string)row["username"];
                            if (!string.IsNullOrWhiteSpace(name)) result.Add(name.Trim());
                        }
                    }
                }
            }
            catch
            {
            }
            return result;
        }

        public static async Task<ApiResult> GetProfileAsync(string username)
        {
            return await GetProfilesAsync(new string[] { username });
        }

        public static async Task<ApiResult> GetProfilesAsync(IEnumerable<string> usernames)
        {
            try
            {
                List<string> names = new List<string>();
                foreach (string username in usernames)
                {
                    string clean = username == null ? "" : username.Trim();
                    if (clean.Length > 0 && !names.Contains(clean)) names.Add(clean);
                }
                if (names.Count == 0) return ApiResult.Ok("Success", "[]");

                List<string> escaped = new List<string>();
                foreach (string name in names) escaped.Add(Uri.EscapeDataString(name.ToLowerInvariant()));
                string url = "rest/v1/launcher_profiles?select=username,display_name,bio,avatar_data&username=in.(" +
                    string.Join(",", escaped) + ")";

                using (var response = await Client.GetAsync(url))
                {
                    string body = await response.Content.ReadAsStringAsync();
                    if (response.IsSuccessStatusCode) return ApiResult.Ok("Success", body);
                    return ApiResult.Fail(ParseError(body, (int)response.StatusCode));
                }
            }
            catch (Exception ex)
            {
                return ApiResult.Fail(ex.Message);
            }
        }

        private static async Task<string> CanonicalAsync(string username)
        {
            string clean = (username ?? "").Trim();
            try
            {
                ApiResult result = await CallRpcAsync("canonical_username", new { p_username = clean });
                if (result.Success)
                {
                    string value = (result.Data ?? "").Trim().Trim('"');
                    if (value.Length > 0 && value != "null") return value;
                }
            }
            catch
            {
            }
            return clean;
        }

        private static string Like(string value)
        {
            string clean = (value ?? "").Trim().Replace("\\", "\\\\").Replace("_", "\\_").Replace("%", "\\%").Replace("*", "");
            return Uri.EscapeDataString(clean);
        }

        public static async Task<ApiResult> ListProfilesAsync(int limit)
        {
            try
            {
                string url = "rest/v1/launcher_profiles?select=username,display_name,bio,avatar_data&order=username.asc&limit=" + limit;
                using (var response = await Client.GetAsync(url))
                {
                    string body = await response.Content.ReadAsStringAsync();
                    if (response.IsSuccessStatusCode) return ApiResult.Ok("Success", body);
                    return ApiResult.Fail(ParseError(body, (int)response.StatusCode));
                }
            }
            catch (Exception ex)
            {
                return ApiResult.Fail(ex.Message);
            }
        }

        public static async Task<ApiResult> SearchProfilesAsync(string query, int limit = 40)
        {
            try
            {
                string clean = new string((query ?? "").Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == '.' || c == ' ').ToArray()).Trim();
                if (clean.Length == 0) return ApiResult.Ok("Success", "[]");

                string pattern = Uri.EscapeDataString("*" + clean + "*");
                string url = "rest/v1/launcher_profiles?select=username,display_name,bio,avatar_data&or=(username.ilike." + pattern +
                    ",display_name.ilike." + pattern + ")&order=username.asc&limit=" + limit;

                using (var response = await Client.GetAsync(url))
                {
                    string body = await response.Content.ReadAsStringAsync();
                    if (response.IsSuccessStatusCode) return ApiResult.Ok("Success", body);
                    return ApiResult.Fail(ParseError(body, (int)response.StatusCode));
                }
            }
            catch (Exception ex)
            {
                return ApiResult.Fail(ex.Message);
            }
        }

        public static Task<ApiResult> SaveProfileAsync(string username, string password, string displayName, string bio, string avatarData)
        {
            return CallRpcAsync("save_launcher_profile", new
            {
                p_username = username == null ? "" : username.Trim(),
                p_password = password ?? "",
                p_display_name = displayName ?? "",
                p_bio = bio ?? "",
                p_avatar_data = avatarData ?? ""
            });
        }

        public static async Task<ApiResult> CheckGitHubUpdateAsync(string currentVersionStr)
        {
            try
            {
                using (var ghClient = new HttpClient())
                {
                    ghClient.DefaultRequestHeaders.UserAgent.Clear();
                    ghClient.DefaultRequestHeaders.UserAgent.ParseAdd("ProjectOLDR-Launcher");

                    using (var resp = await ghClient.GetAsync("https://api.github.com/repos/NexozDeveloper/ProjectOLDR-Launcher/releases/latest"))
                    {
                        if (resp.IsSuccessStatusCode)
                        {
                            string body = await resp.Content.ReadAsStringAsync();
                            JObject rel = JObject.Parse(body);
                            string tag = (string)rel["tag_name"] ?? "";
                            string assetUrl = "";

                            JArray assets = (JArray)rel["assets"];
                            if (assets != null && assets.Count > 0)
                            {
                                foreach (var a in assets)
                                {
                                    string name = (string)a["name"];
                                    if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                                    {
                                        assetUrl = (string)a["browser_download_url"];
                                        break;
                                    }
                                }
                                if (string.IsNullOrEmpty(assetUrl))
                                    assetUrl = (string)assets[0]["browser_download_url"];
                            }

                            if (string.IsNullOrEmpty(assetUrl))
                                assetUrl = (string)rel["html_url"];

                            Version latestVer = NormalizeVersion(tag);
                            Version curVer = NormalizeVersion(currentVersionStr);
                            bool hasUpdate = latestVer > curVer;

                            var outData = new
                            {
                                tag = tag,
                                url = assetUrl,
                                has_update = hasUpdate
                            };

                            return ApiResult.Ok("Success", JsonConvert.SerializeObject(outData));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return ApiResult.Fail("GitHub check error: " + ex.Message);
            }

            return ApiResult.Fail("No releases found.");
        }


        public static async Task<List<AnnouncementItem>> GetAnnouncementsAsync()
        {
            try
            {
                string url = "rest/v1/announcements?select=*&order=created_at.desc";
                using (HttpResponseMessage response = await Client.GetAsync(url))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string body = await response.Content.ReadAsStringAsync();
                        return JsonConvert.DeserializeObject<List<AnnouncementItem>>(body) ?? new List<AnnouncementItem>();
                    }
                }
            }
            catch { }
            return new List<AnnouncementItem>();
        }


        public static async Task<List<VotePoll>> GetVotesAsync(string username)
        {
            try
            {
                string url = "rest/v1/rpc/get_vote_polls";
                var payload = new { p_username = username == null ? "" : username.Trim() };
                string json = JsonConvert.SerializeObject(payload);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                using (HttpResponseMessage response = await Client.PostAsync(url, content))
                {
                    if (response.IsSuccessStatusCode)
                    {
                        string body = await response.Content.ReadAsStringAsync();
                        List<VotePoll> polls = JsonConvert.DeserializeObject<List<VotePoll>>(body) ?? new List<VotePoll>();
                        HashSet<string> ended = await GetEndedPollIdsAsync();
                        foreach (VotePoll poll in polls)
                        {
                            if (!string.IsNullOrWhiteSpace(poll.Id) && ended.Contains(poll.Id.Trim())) poll.Ended = true;
                        }
                        return polls;
                    }
                }
            }
            catch { }
            return new List<VotePoll>();
        }

        public static async Task<HashSet<string>> GetEndedPollIdsAsync()
        {
            HashSet<string> ended = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var response = await Client.GetAsync("rest/v1/launcher_poll_status?select=poll_id"))
                {
                    if (!response.IsSuccessStatusCode) return ended;
                    JArray rows = JArray.Parse(await response.Content.ReadAsStringAsync());
                    foreach (JObject row in rows.OfType<JObject>())
                    {
                        string id = (string)row["poll_id"];
                        if (!string.IsNullOrWhiteSpace(id)) ended.Add(id.Trim());
                    }
                }
            }
            catch
            {
            }
            return ended;
        }

        public static async Task<ApiResult> RecordVisitAsync(string username, string password, string versionId)
        {
            return await CallRpcAsync("launcher_record_visit", new
            {
                p_username = username == null ? "" : username.Trim(),
                p_password = password ?? "",
                p_version_id = versionId ?? ""
            });
        }

        public static async Task<Dictionary<string, long>> GetVersionVisitsAsync()
        {
            Dictionary<string, long> visits = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using (var response = await Client.GetAsync("rest/v1/launcher_version_visits?select=version_id,visits"))
                {
                    if (!response.IsSuccessStatusCode) return visits;
                    JArray rows = JArray.Parse(await response.Content.ReadAsStringAsync());
                    foreach (JObject row in rows.OfType<JObject>())
                    {
                        string id = (string)row["version_id"];
                        if (string.IsNullOrWhiteSpace(id)) continue;
                        long count = row["visits"] == null ? 0 : (long)row["visits"];
                        visits[id.Trim()] = count;
                    }
                }
            }
            catch
            {
            }
            return visits;
        }

        public static async Task<ApiResult> CastVoteAsync(string username, string password, string pollId, int optionIndex)
        {
            return await CallRpcAsync("cast_vote", new
            {
                p_username = username == null ? "" : username.Trim(),
                p_password = password ?? "",
                p_poll_id = pollId ?? "",
                p_option_index = optionIndex
            });
        }


        private static Version NormalizeVersion(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return new Version(1, 0, 0, 0);

            string clean = raw.Trim().TrimStart('v', 'V');
            string[] parts = clean.Split('.');
            int major = parts.Length > 0 && int.TryParse(parts[0], out int v0) ? v0 : 1;
            int minor = parts.Length > 1 && int.TryParse(parts[1], out int v1) ? v1 : 0;
            int build = parts.Length > 2 && int.TryParse(parts[2], out int v2) ? v2 : 0;
            int rev = parts.Length > 3 && int.TryParse(parts[3], out int v3) ? v3 : 0;

            return new Version(major, minor, build, rev);
        }

        private const string VipSetupHint = "The database needs supabase_oldr_vip_update.sql. Run it once in the Supabase SQL editor.";

        private static ApiResult WithVipSetupHint(ApiResult result)
        {
            if (result.Success) return result;
            if (result.Message != null && result.Message.IndexOf("Could not find the function", StringComparison.OrdinalIgnoreCase) >= 0)
                return ApiResult.Fail(VipSetupHint);
            return result;
        }

        public static async Task<bool> IsVipAsync(string username)
        {
            ApiResult result = await CallRpcAsync("launcher_vip_status", new
            {
                p_username = username == null ? "" : username.Trim()
            });
            if (!result.Success) return false;
            return string.Equals((result.Data ?? "").Trim(), "true", StringComparison.OrdinalIgnoreCase);
        }

        public static async Task<ApiResult> GetVipItemsAsync(string username, string password)
        {
            return WithVipSetupHint(await CallRpcAsync("get_vip_items", new
            {
                p_username = username == null ? "" : username.Trim(),
                p_password = password ?? ""
            }));
        }

        public static async Task<ApiResult> ClaimVipAsync(string username, string password, string robloxUsername)
        {
            return WithVipSetupHint(await CallRpcAsync("launcher_claim_vip", new
            {
                p_username = username == null ? "" : username.Trim(),
                p_password = password ?? "",
                p_roblox_username = robloxUsername == null ? "" : robloxUsername.Trim()
            }));
        }

        public static async Task<BanStatus> GetBanStatusAsync(string username)
        {
            try
            {
                ApiResult result = await CallRpcAsync("launcher_ban_status", new
                {
                    p_username = username == null ? "" : username.Trim()
                });
                if (!result.Success) return null;
                return JsonConvert.DeserializeObject<BanStatus>(result.Data ?? "");
            }
            catch
            {
                return null;
            }
        }

        public static async Task<ApiResult> AdminListVipItemsAsync(AdminSession session)
        {
            return WithVipSetupHint(await CallRpcAsync("admin_list_vip_items", new
            {
                p_username = session.Username,
                p_password = session.Password
            }));
        }

        public static async Task<ApiResult> AdminSaveVipItemAsync(AdminSession session, VipItem item)
        {
            string id = string.IsNullOrWhiteSpace(item.Id) ? null : item.Id.Trim();
            return WithVipSetupHint(await CallRpcAsync("admin_save_vip_item", new
            {
                p_username = session.Username,
                p_password = session.Password,
                p_id = id,
                p_title = (item.Title ?? "").Trim(),
                p_description = (item.Description ?? "").Trim(),
                p_category = string.IsNullOrWhiteSpace(item.Category) ? "Tool" : item.Category.Trim(),
                p_url = (item.Url ?? "").Trim(),
                p_button_label = (item.ButtonLabel ?? "").Trim(),
                p_sort_order = item.SortOrder,
                p_is_active = item.IsActive
            }));
        }

        public static async Task<ApiResult> AdminDeleteVipItemAsync(AdminSession session, string id)
        {
            return WithVipSetupHint(await CallRpcAsync("admin_delete_vip_item", new
            {
                p_username = session.Username,
                p_password = session.Password,
                p_id = id
            }));
        }

        public static async Task<ApiResult> AdminListVipMembersAsync(AdminSession session)
        {
            return WithVipSetupHint(await CallRpcAsync("admin_list_vip_members", new
            {
                p_username = session.Username,
                p_password = session.Password
            }));
        }

        public static async Task<ApiResult> AdminSetVipAsync(AdminSession session, string target, bool vip)
        {
            return WithVipSetupHint(await CallRpcAsync("admin_set_vip", new
            {
                p_username = session.Username,
                p_password = session.Password,
                p_target = (target ?? "").Trim(),
                p_vip = vip
            }));
        }

        public static async Task<ApiResult> AdminListBansAsync(AdminSession session)
        {
            return WithVipSetupHint(await CallRpcAsync("admin_list_bans", new
            {
                p_username = session.Username,
                p_password = session.Password
            }));
        }

        public static async Task<ApiResult> AdminBanUserAsync(AdminSession session, string target, string reason, int hours)
        {
            return WithVipSetupHint(await CallRpcAsync("admin_ban_user", new
            {
                p_username = session.Username,
                p_password = session.Password,
                p_target = (target ?? "").Trim(),
                p_reason = (reason ?? "").Trim(),
                p_hours = hours
            }));
        }

        public static async Task<ApiResult> AdminUnbanUserAsync(AdminSession session, string target)
        {
            return WithVipSetupHint(await CallRpcAsync("admin_unban_user", new
            {
                p_username = session.Username,
                p_password = session.Password,
                p_target = (target ?? "").Trim()
            }));
        }

        private const string ChristmasSetupHint = "The database needs supabase_oldr_christmas_update.sql. Run it once in the Supabase SQL editor.";

        private static ApiResult WithChristmasSetupHint(ApiResult result)
        {
            if (result.Success) return result;
            if (result.Message != null && result.Message.IndexOf("Could not find the function", StringComparison.OrdinalIgnoreCase) >= 0)
                return ApiResult.Fail(ChristmasSetupHint);
            return result;
        }

        public static async Task<VipInfo> GetVipInfoAsync(string username)
        {
            ApiResult result = await CallRpcAsync("launcher_vip_info", new
            {
                p_username = username == null ? "" : username.Trim()
            });
            if (result.Success)
            {
                VipInfo info = VipInfo.Parse(result.Data);
                if (info != null) return info;
            }

            bool vip = await IsVipAsync(username);
            return new VipInfo { Vip = vip, Permanent = vip };
        }

        public static async Task<ApiResult> GetGiftStatusAsync(string username, string password)
        {
            return WithChristmasSetupHint(await CallRpcAsync("launcher_gift_status", new
            {
                p_username = username == null ? "" : username.Trim(),
                p_password = password ?? ""
            }));
        }

        public static async Task<ApiResult> ClaimGiftAsync(string username, string password, int day)
        {
            return WithChristmasSetupHint(await CallRpcAsync("launcher_gift_claim", new
            {
                p_username = username == null ? "" : username.Trim(),
                p_password = password ?? "",
                p_day = day
            }));
        }

        private static async Task<ApiResult> CallRpcAsync(string functionName, object payload)
        {
            try
            {
                string json = JsonConvert.SerializeObject(payload);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                using (HttpResponseMessage response = await Client.PostAsync("rest/v1/rpc/" + functionName, content))
                {
                    string body = await response.Content.ReadAsStringAsync();
                    if (response.IsSuccessStatusCode)
                        return ApiResult.Ok("Success", body);

                    return ApiResult.Fail(ParseError(body, (int)response.StatusCode));
                }
            }
            catch (HttpRequestException)
            {
                return ApiResult.Fail("Connection failed. Check network.");
            }
            catch (Exception ex)
            {
                return ApiResult.Fail("Database error: " + ex.Message);
            }
        }

        private static string ParseError(string body, int statusCode)
        {
            try
            {
                JObject error = JObject.Parse(body);
                string message = (string)error["message"];
                string code = (string)error["code"];

                if (!string.IsNullOrWhiteSpace(message) && message.StartsWith("RATE_LIMIT", StringComparison.OrdinalIgnoreCase))
                    return "Rate limited. Please retry later.";

                if (!string.IsNullOrWhiteSpace(message))
                    return message;

                if (!string.IsNullOrWhiteSpace(code))
                    return "Supabase error (" + code + ").";
            }
            catch { }

            return "Error (HTTP " + statusCode + ").";
        }

        private static string LoadClientId()
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ProjectOLDR");
            string path = Path.Combine(folder, "client.id");

            try
            {
                Directory.CreateDirectory(folder);
                if (File.Exists(path))
                {
                    string existing = File.ReadAllText(path).Trim();
                    if (Guid.TryParse(existing, out _))
                        return existing;
                }

                string id = Guid.NewGuid().ToString();
                File.WriteAllText(path, id);
                return id;
            }
            catch
            {
                return Guid.NewGuid().ToString();
            }
        }
    }
}
