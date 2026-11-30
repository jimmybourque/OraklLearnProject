using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class FinetunePromptTransaction : TransactionBase
    {
        public const string SCHEMA = "FINETUNE-PROMPT-REQUEST-V1";

        public FinetunePromptTransaction()
        {
            Schema = SCHEMA;
            Version = 1;
        }

        [SwaggerSchema("The user-provided information about the book.")]
        [JsonPropertyOrder(20)]
        [JsonPropertyName("settings")]
        public FinetuneSettings? Settings { get; set; }

        [SwaggerSchema("The list of a few generated subjects from the given user information, from which the user will choose one.")]
        [JsonPropertyOrder(21)]
        [JsonPropertyName("prompts")]
        public string[]? Prompts { get; set; }

        [SwaggerSchema("The cost provided to the user to fine-tune the subject.")]
        [JsonPropertyOrder(22)]
        [JsonPropertyName("presentedCost")]
        public decimal PresentedCost { get; set; }

        protected override string GetContextLanguage() => Settings?.Language;

        public override string GetLabel() => TransactionMessages.FinetunePromptLabel;
    }
}
