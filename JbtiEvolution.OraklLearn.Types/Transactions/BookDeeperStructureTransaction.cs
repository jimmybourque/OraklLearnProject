using JbtiEvolution.OraklLearn.Types.Models;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class BookDeeperStructureTransaction : TransactionBase
    {
        public const string SCHEMA = "BOOK-STRUCTURE-DEEPER-REQUEST-V1";

        public BookDeeperStructureTransaction()
        {
            Schema = SCHEMA;
            Version = 1;
        }

        [JsonPropertyOrder(20)]
        [JsonPropertyName("settings")]
        public BookDeeperSettings? Settings { get; set; }

        [JsonPropertyOrder(21)]
        [JsonPropertyName("structure")]
        public BookStructure? Structure { get; set; }

        [JsonPropertyOrder(22)]
        [JsonPropertyName("subject")]
        public string? Subject { get; set; }

        [JsonPropertyOrder(23)]
        [JsonPropertyName("keywords")]
        public string? Keywords { get; set; }

        [JsonPropertyOrder(24)]
        [JsonPropertyName("presentedCost")]
        public decimal PresentedCost { get; set; }

        protected override string GetContextLanguage() => Settings?.Language;

        public override string GetLabel() => TransactionMessages.BookDeeperStructureLabel;
    }
}
