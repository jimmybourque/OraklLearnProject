using JbtiEvolution.OraklLearn.Types.Models;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class ContentTunerTransaction : TransactionBase
    {
        public const string SCHEMA = "CONTENT-TUNER-REQUEST-V1";

        public ContentTunerTransaction()
        {
            Schema = SCHEMA;
            Version = 1;
        }

        [JsonPropertyOrder(21)]
        [JsonPropertyName("language")]
        [Length(2, 2)]
        public string? Language { get; set; }

        [JsonPropertyOrder(22)]
        [JsonPropertyName("settings")]
        public ContentObjectiveSettings Settings { get; set; }

        [JsonPropertyOrder(23)]
        [JsonPropertyName("content")]
        public string Content { get; set; }

        [JsonPropertyOrder(24)]
        [JsonPropertyName("tunedContent")]
        public string? TunedContent { get; set; }

        [JsonPropertyOrder(25)]
        [JsonPropertyName("history")]
        public List<string> History { get; set; }

        protected override string GetContextLanguage() => Language;

        public override string GetLabel() => TransactionMessages.ContentTunerLabel;
    }
}
