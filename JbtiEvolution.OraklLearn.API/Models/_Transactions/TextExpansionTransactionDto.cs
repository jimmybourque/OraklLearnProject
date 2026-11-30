using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class TextExpansionTransactionDto: TransactionDto
    {
        public TextExpansionTransactionDto() { }

        public TextExpansionTransactionDto(TextExpansionTransaction data)
            :base(data)
        {
            Content = data.Content;
            ExpandedContent = data.ExpandedContent;
            Level = data.Level;
            Layout = data.Layout;
        }

        [SwaggerSchema("The original text provided by the user.")]
        [JsonPropertyOrder(21)]
        [JsonPropertyName("content")]
        public string Content { get; set; }

        [SwaggerSchema("The expanded content based on the expansion level.")]
        [JsonPropertyOrder(22)]
        [JsonPropertyName("expandedContent")]
        public string? ExpandedContent { get; set; }

        [SwaggerSchema("The expansion level defined by the user.")]
        [JsonPropertyOrder(23)]
        [JsonPropertyName("level")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TextExpansionLevel Level { get; set; }

        [SwaggerSchema("Choose between paragraphs or a more advanced format with lists, tables, and styles.")]
        [JsonPropertyOrder(24)]
        [JsonPropertyName("layout")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TextLayout Layout { get; set; }
    }
}
