using System.Collections.Generic;
using Newtonsoft.Json;

namespace ProjectOLDR
{
    public sealed class AnnouncementItem
    {
        [JsonProperty("id")]
        public string Id { get; set; } = "";

        [JsonProperty("title")]
        public string Title { get; set; } = "";

        [JsonProperty("body")]
        public string Body { get; set; } = "";

        [JsonProperty("author")]
        public string Author { get; set; } = "";

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; } = "";
    }

    public sealed class VoteOption
    {
        [JsonProperty("index")]
        public int Index { get; set; }

        [JsonProperty("label")]
        public string Label { get; set; } = "";

        [JsonProperty("votes")]
        public int Votes { get; set; }
    }

    public sealed class VotePoll
    {
        [JsonProperty("id")]
        public string Id { get; set; } = "";

        [JsonProperty("question")]
        public string Question { get; set; } = "";

        [JsonProperty("author")]
        public string Author { get; set; } = "";

        [JsonProperty("created_at")]
        public string CreatedAt { get; set; } = "";

        [JsonProperty("options")]
        public List<VoteOption> Options { get; set; } = new List<VoteOption>();

        [JsonProperty("my_vote")]
        public int MyVote { get; set; } = -1;

        [JsonProperty("ended")]
        public bool Ended { get; set; }
    }
}
