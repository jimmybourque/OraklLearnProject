using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class TextExpansionTransaction : TransactionBase
    {
        public const string SCHEMA = "TEXT-EXPANSION-REQUEST-V1";

        public TextExpansionTransaction()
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
        [JsonPropertyName("expandedContent")]
        public string? ExpandedContent { get; set; }

        [JsonPropertyOrder(24)]
        [JsonPropertyName("level")]
        public TextExpansionLevel Level { get; set; }


        [JsonPropertyOrder(25)]
        [JsonPropertyName("layout")]
        public TextLayout Layout { get; set; }

        [JsonPropertyOrder(26)]
        [JsonPropertyName("bookTitle")]
        public string? BookTitle { get; set; }

        [JsonPropertyOrder(27)]
        [JsonPropertyName("sectionTitle")]
        public string? SectionTitle { get; set; }

        [JsonPropertyOrder(28)]
        [JsonPropertyName("chapterTitle")]
        public string? ChapterTitle { get; set; }

        protected override string GetContextLanguage() => Language;

        public override string GetLabel() => TransactionMessages.TextExpansionLabel;
    }
}
