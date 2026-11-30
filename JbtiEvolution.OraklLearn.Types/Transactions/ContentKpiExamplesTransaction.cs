using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class ContentKpiExamplesTransaction : TransactionBase
    {
        public const string SCHEMA = "CONTENT-KPI-REFERENCE-REQUEST-V1";

        public ContentKpiExamplesTransaction()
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
        [JsonPropertyName("measure")]
        public ContentKpiMeasure Measure { get; set; }

        [JsonPropertyOrder(24)]
        [JsonPropertyName("examples")]
        public ContentKpiExample[] Examples { get; set; }

        protected override string GetContextLanguage() => Language;

        public override string GetLabel() => TransactionMessages.ContentKpiExamplesLabel;
    }
}
