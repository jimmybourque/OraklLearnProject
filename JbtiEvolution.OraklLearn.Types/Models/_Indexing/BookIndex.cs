using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class BookIndex
    {
        [JsonPropertyName("indexSchemaVersion")]
        public int IndexSchemaVersion { get; set; } = 2;
        [JsonPropertyName("lastUpdate")]
        public DateTime LastUpdate { get; set; }

        [JsonPropertyName("items")]
        public List<BookIndexEntry> Items { get; set; } = [];
    }

    public class BookIndexEntry: BagItemBase
    {
        [JsonPropertyName("bid")]
        public Guid BID { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("date")]
        public DateTime Date { get; set; }

        [JsonPropertyName("language")]
        public string Language { get; set; } = "";

        [JsonPropertyName("author")]
        public string Author { get; set; } = "";

        [JsonPropertyName("summary")]
        public string Summary { get; set; }

        [JsonPropertyName("readingTime")]
        public TimeSpan ReadingTime { get; set; }

        [JsonPropertyName("audioTime")]
        public TimeSpan? AudioTime { get; set; }

        [JsonPropertyName("tags")]
        public List<string> Tags { get; set; }

        [JsonPropertyName("chapters")]
        public List<string> Chapters { get; set; }
    }
}
