using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class TextExpansionRequest
    {
        [SwaggerSchema("The original text provided by the user.")]
        [JsonPropertyName("content")]
        public required string Content { get; set; }

        [SwaggerSchema("The expansion depth level of the text provided by the user.")]
        [JsonPropertyName("level")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TextExpansionLevel Level { get; set; }

        [SwaggerSchema("Choose between paragraphs or a more advanced format with lists, tables, and styles.")]
        [JsonPropertyName("layout")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TextLayout Layout { get; set; }

        [SwaggerSchema("Optional book title to help the AI focus or narrow down the information..")]
        [JsonPropertyName("bookTitle")]
        public string? BookTitle { get; set; }

        [SwaggerSchema("Optional section title to help the AI focus or narrow down the information.")]
        [JsonPropertyName("sectionTitle")]
        public string? SectionTitle { get; set; }

        [SwaggerSchema("Optional chapter title to help the AI focus or narrow down the information.")]
        [JsonPropertyName("chapterTitle")]
        public string? ChapterTitle { get; set; }
    }
}
