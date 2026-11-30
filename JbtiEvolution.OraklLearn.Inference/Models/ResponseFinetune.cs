using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.OpenAI.Models
{
    public class ResponseFinetune
    {
        [JsonPropertyName("prompts")]
        public string[]? Prompts { get; set; }
    }
}
