using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ExamFlowQuestions
    {
        [JsonPropertyName("steps")]
        public ExamFlowStepQuestions[]? Steps { get; set; }

        [JsonPropertyName("status")]
        public string? Status { get; set; }
    }

    public class ExamFlowStepQuestions
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }

        [JsonPropertyName("explanation")]
        public string? Explanation { get; set; }
    }
}
