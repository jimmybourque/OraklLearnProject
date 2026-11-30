using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class FinancialProfile
    {
        [JsonPropertyName("credits")]
        public int Credits { get; set; }

        [JsonPropertyName("costing")]
        public CostingProfile?Costing { get; set; }

    }
}
