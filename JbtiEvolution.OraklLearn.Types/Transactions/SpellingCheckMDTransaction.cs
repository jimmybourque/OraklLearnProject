using JbtiEvolution.OraklLearn.Types.Messaging;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class SpellingCheckMdTransaction : TransactionBase
    {
        public const string SCHEMA = "SPELLING-CHECK-MD-V1";

        public SpellingCheckMdTransaction()
        {
            Schema = SCHEMA;
            Version = 1;
        }

        [JsonPropertyOrder(20)]
        [JsonPropertyName("text")]
        public string Text { get; set; }

        [JsonPropertyOrder(21)]
        [JsonPropertyName("language")]
        public string Language { get; set; }

        [JsonPropertyOrder(22)]
        [JsonPropertyName("matches")]
        public SpellingCheckMdItem[]? Matches { get; set; }

        protected override string GetContextLanguage() => Language;

        public override string GetLabel() => TransactionMessages.SpellingCheckMDLabel;
    }

    public class SpellingCheckMdItem
    {
        [JsonPropertyOrder(0)]
        [JsonPropertyName("message")]
        public string Message { get; set; }

        [JsonPropertyOrder(1)]
        [JsonPropertyName("entire_phrase")]
        public string EntirePhrase { get; set; }

        [JsonPropertyOrder(2)]
        [JsonPropertyName("original")]
        public string Original { get; set; }

        [JsonPropertyOrder(3)]
        [JsonPropertyName("replacements")]
        public string[] Replacements { get; set; }
    }
}
