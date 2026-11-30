using JbtiEvolution.OraklLearn.Types.Models;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class StructureTextTransaction : TransactionBase
    {
        public const string SCHEMA = "STRUCTURE-TEXT-REQUEST-V1";

        public StructureTextTransaction()
        {
            Schema = SCHEMA;
            Version = 1;
        }

        [JsonPropertyOrder(21)]
        [JsonPropertyName("language")]
        [Length(2, 2)]
        public string? Language { get; set; }

        [JsonPropertyOrder(22)]
        [JsonPropertyName("content")]
        public string Content { get; set; }

        [JsonPropertyOrder(23)]
        [JsonPropertyName("structuredContent")]
        public string? StructuredContent { get; set; }

        [JsonPropertyOrder(24)]
        [JsonPropertyName("layout")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public TextLayout Layout { get; set; }

        protected override string GetContextLanguage() => Language;

        public override string GetLabel() => TransactionMessages.StructureTextLabel;
    }
}
