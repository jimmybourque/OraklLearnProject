using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ExamIndex
    {
        [JsonPropertyName("indexSchemaVersion")]
        public int IndexSchemaVersion { get; set; } = 2;
        [JsonPropertyName("lastUpdate")]
        public DateTime LastUpdate { get; set; }

        [JsonPropertyName("items")]
        public List<ExamIndexEntry> Items { get; set; } = [];
    }

    public class ExamIndexEntry: BagItemBase
    {
        [JsonPropertyName("eid")]
        public Guid EID { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("date")]
        public DateTime Date { get; set; }

        [JsonPropertyName("language")]
        public string Language { get; set; } = "";

        [JsonPropertyName("bid")]
        public Guid BID { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; } = "";

        [JsonPropertyName("questionTypes")]
        public List<string> QuestionTypes { get; set; } = [];

        [JsonPropertyName("questionCount")]
        public int QuestionCount { get; set; }

    }
}
