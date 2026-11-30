using JbtiEvolution.OraklLearn.Types.Models;
using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.OpenAI.Models
{
    public class ResponseChat
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("object")]
        public string? Object { get; set; }

        [JsonPropertyName("created")]
        public long Created { get; set; }

        [JsonPropertyName("model")]
        public string? Model { get; set; }

        [JsonPropertyName("choices")]
        public IncomeChoiceItem[]? Choices { get; set; }

        [JsonPropertyName("usage")]
        public IncomeUsage? Usage { get; set; }
    }


    [DebuggerDisplay("{Index} - {Message.Content}")]
    public class IncomeChoiceItem
    {
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [JsonPropertyName("message")]
        public IncomeMessage? Message { get; set; }

        [JsonPropertyName("logprobs")]
        public string? LogProbs { get; set; }

        [JsonPropertyName("finish_reason")]
        public string? FinishReason { get; set; }

        [JsonPropertyName("system_fingerprint")]
        public string? SystemFingerprint { get; set; }
    }

    [DebuggerDisplay("{Role} - {Content}")]
    public class IncomeMessage
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }

        [JsonPropertyName("role")]
        public string? Role { get; set; }

        [JsonPropertyName("refusal")]
        public string? Refusal { get; set; }
    }
}
