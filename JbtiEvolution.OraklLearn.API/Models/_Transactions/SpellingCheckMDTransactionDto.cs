using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class SpellingCheckMDTransactionDto : TransactionDto
    {
        [SwaggerSchema("List of spelling issues identified in the text.")]
        [JsonPropertyName("matches")]
        public SpellingCheckMdMatch[] Matches { get; set; }

        public SpellingCheckMDTransactionDto() { }

        public SpellingCheckMDTransactionDto(SpellingCheckMdTransaction data)
            : base(data)
        {
            Matches = JsonTool.Copy<SpellingCheckMdMatch[], SpellingCheckMdItem[]?>(data.Matches)!;
        }
    }


    public class SpellingCheckMdMatch
    {
        [SwaggerSchema("Indicates the reason why a spelling issue has been reported.")]
        [JsonPropertyOrder(0)]
        [JsonPropertyName("message")]
        public string Message { get; set; }

        [SwaggerSchema("The original phrase that includes the spelling issue.")]
        [JsonPropertyOrder(1)]
        [JsonPropertyName("entire_phrase")]
        public string EntirePhrase { get; set; }

        [SwaggerSchema("The text that should be changed by a replacement suggestion.")]
        [JsonPropertyOrder(2)]
        [JsonPropertyName("original")]
        public string Original { get; set; }

        [SwaggerSchema("Replacement suggestions to substitute the text identified by the 'Original' value.")]
        [JsonPropertyOrder(3)]
        [JsonPropertyName("replacements")]
        public string[] Replacements { get; set; }
    }
}