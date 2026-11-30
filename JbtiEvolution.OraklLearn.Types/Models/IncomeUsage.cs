using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    [DebuggerDisplay("TotalTokens={TotalTokens}, PromptTokens={PromptTokens}, CompletionTokens={CompletionTokens}")]
    public class IncomeUsage
    {
        [JsonPropertyName("prompt_tokens")]
        public int PromptTokens { get; set; }

        [JsonPropertyName("completion_tokens")]
        public int CompletionTokens { get; set; }

        [JsonPropertyName("total_tokens")]
        public int TotalTokens { get; set; }

        public override string ToString()
        {
            return $"TotalTokens={TotalTokens}, Prompt={PromptTokens}, Completion={CompletionTokens}";
        }

        public static IncomeUsage operator +(IncomeUsage c1, IncomeUsage c2)
        {
            return new IncomeUsage()
            {
                TotalTokens = c1.TotalTokens + c2.TotalTokens,
                PromptTokens = c1.PromptTokens + c2.PromptTokens,
                CompletionTokens = c1.CompletionTokens + c2.CompletionTokens
            };
        }

        public void Increment(IncomeUsage usage)
        {
            PromptTokens = PromptTokens + usage.PromptTokens;
            CompletionTokens = CompletionTokens + usage.CompletionTokens;
            TotalTokens = TotalTokens + usage.TotalTokens;
        }

        public void Set(IncomeUsage usage)
        {
            PromptTokens = usage.PromptTokens;
            CompletionTokens = usage.CompletionTokens;
            TotalTokens = usage.TotalTokens;
        }
    }
}
