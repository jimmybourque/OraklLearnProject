using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ContentTunerRequest
    {
        [SwaggerSchema("User-defined specifications for content tuning.")]
        [JsonPropertyName("settings")]
        public required ContentObjectiveSettings Settings { get; set; }

        [SwaggerSchema("The original text provided by the user.")]
        [JsonPropertyName("content")]
        public required string Content { get; set; }
    }
}
