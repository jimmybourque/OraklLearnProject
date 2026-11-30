using JbtiEvolution.OraklLearn.Types.Models;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ExamEditorReviewRequest
    {
        [JsonPropertyOrder(0)]
        [JsonPropertyName("language")]
        public required string Language { get; set; }

        [JsonPropertyOrder(1)]
        [JsonPropertyName("questions")]
        public List<ExamQuestion> Questions { get; set; } = [];
    }
}
