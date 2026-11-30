using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.OpenAI.Models
{
    public class RequestModeration(string input)
    {
        [JsonPropertyName("input")]
        public string Input { get; set; } = input;
    }
}
