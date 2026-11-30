using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ExamLineLinkQuestions
    {
        [JsonPropertyName("items")]
        public ExamLineLinkQuestion[] Items { get; set; }
    }

    public class ExamLineLinkQuestion
    {
        [JsonPropertyName("affirmation")]
        public string? Affirmation { get; set; }

        [JsonPropertyName("cause")]
        public string? Cause { get; set; }

        [JsonPropertyName("effect")]
        public string? Effect { get; set; }
    }
}
