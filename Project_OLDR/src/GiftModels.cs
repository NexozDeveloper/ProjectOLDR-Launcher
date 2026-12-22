using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;

namespace ProjectOLDR
{
    public sealed class VipInfo
    {
        [JsonProperty("vip")]
        public bool Vip { get; set; }

        [JsonProperty("permanent")]
        public bool Permanent { get; set; }

        [JsonProperty("expires_at")]
        public string ExpiresAt { get; set; } = "";

        [JsonProperty("server_now")]
        public string ServerNow { get; set; } = "";

        public static VipInfo Parse(string json)
        {
            try
            {
                return JsonConvert.DeserializeObject<VipInfo>(json ?? "");
            }
            catch
            {
                return null;
            }
        }
    }

    public sealed class GiftStatus
    {
        [JsonProperty("today_day")]
        public int TodayDay { get; set; }

        [JsonProperty("total_days")]
        public int TotalDays { get; set; } = 5;

        [JsonProperty("start_date")]
        public string StartDate { get; set; } = "";

        [JsonProperty("claimed")]
        public List<int> Claimed { get; set; } = new List<int>();

        [JsonProperty("vip_permanent")]
        public bool VipPermanent { get; set; }

        [JsonProperty("vip_expires_at")]
        public string VipExpiresAt { get; set; } = "";

        [JsonProperty("server_now")]
        public string ServerNow { get; set; } = "";

        [JsonProperty("christmas_at")]
        public string ChristmasAt { get; set; } = "";

        [JsonProperty("event_end_at")]
        public string EventEndAt { get; set; } = "";

        [JsonIgnore]
        public bool EventLive
        {
            get { return TodayDay >= 1 && TodayDay <= TotalDays; }
        }

        [JsonIgnore]
        public bool HasAvailable
        {
            get
            {
                if (!EventLive) return false;
                for (int day = 1; day <= TotalDays && day <= TodayDay; day++)
                {
                    if (!Claimed.Contains(day)) return true;
                }
                return false;
            }
        }

        public static int RewardDays(int day)
        {
            return 1 << Math.Max(0, Math.Min(day - 1, 20));
        }

        public DateTime FirstDay()
        {
            DateTime parsed;
            if (DateTime.TryParseExact(StartDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsed)) return parsed;
            return new DateTime(2026, 12, 21);
        }

        public static GiftStatus Parse(string json)
        {
            try
            {
                return JsonConvert.DeserializeObject<GiftStatus>(json ?? "");
            }
            catch
            {
                return null;
            }
        }

        public static DateTimeOffset? ParseTime(string raw)
        {
            DateTimeOffset parsed;
            if (!string.IsNullOrWhiteSpace(raw) && DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out parsed)) return parsed;
            return null;
        }
    }

    public sealed class GiftClaimResult
    {
        [JsonProperty("days_granted")]
        public int DaysGranted { get; set; }

        [JsonProperty("vip_permanent")]
        public bool VipPermanent { get; set; }

        [JsonProperty("vip_expires_at")]
        public string VipExpiresAt { get; set; } = "";

        [JsonProperty("server_now")]
        public string ServerNow { get; set; } = "";

        public static GiftClaimResult Parse(string json)
        {
            try
            {
                return JsonConvert.DeserializeObject<GiftClaimResult>(json ?? "");
            }
            catch
            {
                return null;
            }
        }
    }
}
