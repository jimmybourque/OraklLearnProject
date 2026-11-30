using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ExamEditorRequest
    {
        [JsonPropertyOrder(0)]
        [JsonPropertyName("eid")]
        public Guid Eid { get; set; }

        [JsonPropertyOrder(1)]
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [JsonPropertyName("date")]
        public string? Date { get; set; }

        [JsonPropertyOrder(2)]
        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyOrder(3)]
        [JsonPropertyName("questions")]
        public List<ExamQuestion> Questions { get; set; } = [];

        [JsonPropertyOrder(6)]
        [JsonPropertyName("scores")]
        public ExamScores? Scores { get; set; }

        [JsonPropertyName("countdownOption")]
        public string? CountdownOption { get; set; }

        [JsonPropertyName("countdownMinutes")]
        public int CountdownMinutes { get; set; }

        [JsonPropertyName("userId")]
        public string? UserId { get; set; }

        [JsonPropertyName("version")]
        public int Version { get; set; }

        [SwaggerSchema("The language of the content.")]
        [JsonPropertyName("language")]
        public string Language { get; set; }
    }
}
