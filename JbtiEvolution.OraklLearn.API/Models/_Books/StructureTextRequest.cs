using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class StructureTextRequest
    {
        [JsonPropertyOrder(22)]
        [SwaggerSchema("The original text provided by the user.")]
        [JsonPropertyName("content")]
        public required string Content { get; set; }

        [SwaggerSchema("Choose between paragraphs or a more advanced format with lists, tables, and styles.")]
        [JsonPropertyName("layout")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TextLayout Layout { get; set; }
    }
}
