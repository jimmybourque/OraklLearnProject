using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ExamWordBoxQuestions
    {
        [JsonPropertyName("items")]
        public List<ExamWordBoxQuestion> Items { get; set; } = [];
    }

    public class ExamWordBoxQuestion
    {
        [JsonPropertyName("content")]
        public string Content { get; set; }

        [JsonPropertyName("words")]
        public List<string> Words { get; set; } = [];

        [JsonPropertyName("badwords")]
        public List<string> Badwords { get; set; } = [];
    }
}
