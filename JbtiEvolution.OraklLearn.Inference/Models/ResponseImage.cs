using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.OpenAI.Models
{
    public class ResponseImage
    {
        [JsonPropertyName("created")]
        public long Created { get; set; }

        [JsonPropertyName("data")]
        public ResponseDallEData[]? Data { get; set; }
    }

    [DebuggerDisplay("{RevisedPrompt}")]
    public class ResponseDallEData
    {
        [JsonPropertyName("revised_prompt")]
        public string? RevisedPrompt { get; set; }

        [JsonPropertyName("b64_json")]
        public string? Base64 { get; set; }
    }
}