using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class BookStructureTransaction : TransactionBase
    {
        public const string SCHEMA = "BOOK-STRUCTURE-REQUEST-V1";

        public BookStructureTransaction()
        {
            Schema = SCHEMA;
            Version = 1;
        }

        [SwaggerSchema("The user-provided information about the book.")]
        [JsonPropertyOrder(20)]
        [JsonPropertyName("settings")]
        public BookSettings? Settings { get; set; }

        [SwaggerSchema("the book structure that was generated.")]
        [JsonPropertyOrder(21)]
        [JsonPropertyName("structure")]
        public BookStructure? Structure { get; set; }

        protected override string GetContextLanguage() => Settings?.Language;

        public override string GetLabel() => TransactionMessages.BookStructureLabel;
    }
}
