using System;
using System.Globalization;
using Newtonsoft.Json;

namespace ProjectOLDR
{
    public sealed class VipItem
    {
        [JsonProperty("id")]
        public string Id { get; set; } = "";

        [JsonProperty("title")]
        public string Title { get; set; } = "";

        [JsonProperty("description")]
        public string Description { get; set; } = "";

        [JsonProperty("category")]
        public string Category { get; set; } = "Tool";

        [JsonProperty("url")]
        public string Url { get; set; } = "";

        [JsonProperty("button_label")]
        public string ButtonLabel { get; set; } = "";

        [JsonProperty("sort_order")]
        public int SortOrder { get; set; }

        [JsonProperty("is_active")]
        public bool IsActive { get; set; } = true;

        [JsonIgnore]
        public string DisplayCategory => string.IsNullOrWhiteSpace(Category) ? "Other" : Category.Trim();
    }

    public sealed class VipMember
    {
        [JsonProperty("username")]
        public string Username { get; set; } = "";

        [JsonProperty("roblox_username")]
        public string RobloxUsername { get; set; } = "";

        [JsonProperty("source")]
        public string Source { get; set; } = "";

        [JsonProperty("granted_at")]
        public string GrantedAt { get; set; } = "";

        [JsonProperty("expires_at")]
        public string ExpiresAt { get; set; } = "";
    }

    public sealed class BanRecord
    {
        [JsonProperty("username")]
        public string Username { get; set; } = "";

        [JsonProperty("reason")]
        public string Reason { get; set; } = "";

        [JsonProperty("banned_by")]
        public string BannedBy { get; set; } = "";

        [JsonProperty("banned_at")]
        public string BannedAt { get; set; } = "";

        [JsonProperty("expires_at")]
        public string ExpiresAt { get; set; } = "";

        [JsonIgnore]
        public bool IsPermanent => string.IsNullOrWhiteSpace(ExpiresAt);

        [JsonIgnore]
        public bool IsActive
        {
            get
            {
                if (IsPermanent) return true;
                DateTime expires;
                if (!DateTime.TryParse(ExpiresAt, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out expires)) return true;
                return expires > DateTime.UtcNow;
            }
        }

        [JsonIgnore]
        public string Summary
        {
            get
            {
                if (IsPermanent) return "Banned permanently";
                DateTime expires;
                if (DateTime.TryParse(ExpiresAt, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out expires))
                    return "Banned until " + expires.ToLocalTime().ToString("MMM d, yyyy HH:mm", CultureInfo.InvariantCulture);
                return "Temporarily banned";
            }
        }
    }

    public sealed class BanStatus
    {
        [JsonProperty("banned")]
        public bool Banned { get; set; }

        [JsonProperty("permanent")]
        public bool Permanent { get; set; }

        [JsonProperty("reason")]
        public string Reason { get; set; } = "";

        [JsonProperty("expires_at")]
        public string ExpiresAt { get; set; } = "";

        [JsonIgnore]
        public string Message
        {
            get
            {
                string reason = string.IsNullOrWhiteSpace(Reason) ? "No reason given." : Reason.Trim();
                if (Permanent) return "Your account was banned. Reason: " + reason;
                DateTime expires;
                if (DateTime.TryParse(ExpiresAt, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out expires))
                    return "Your account is banned until " + expires.ToLocalTime().ToString("MMM d, yyyy HH:mm", CultureInfo.InvariantCulture) + ". Reason: " + reason;
                return "Your account is temporarily banned. Reason: " + reason;
            }
        }
    }
}
