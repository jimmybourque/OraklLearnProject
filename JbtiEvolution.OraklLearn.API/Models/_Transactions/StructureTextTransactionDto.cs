using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class StructureTextTransactionDto: TransactionDto
    {
        public StructureTextTransactionDto() { }

        public StructureTextTransactionDto(StructureTextTransaction data)
            :base(data)
        {
            Content = data.Content;
            StructuredContent = data.StructuredContent;
            Layout = data.Layout;
        }

        [SwaggerSchema("The original text provided by the user.")]
        [JsonPropertyName("content")]
        public string Content { get; set; }

        [SwaggerSchema("The formatted and structured text.")]
        [JsonPropertyName("structuredContent")]
        public string? StructuredContent { get; set; }

        [SwaggerSchema("Value that defines a simple or complex content structure.")]
        [JsonPropertyName("layout")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TextLayout Layout { get; set; }
    }
}
