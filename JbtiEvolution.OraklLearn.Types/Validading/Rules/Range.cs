using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    [DebuggerDisplay("Minimum={Minimum}, Maximum={Maximum}")]
    public class Range
    {
        [JsonPropertyName("label")]
        public required string Label { get; set; }

        [JsonPropertyName("minimum")]
        public int Minimum { get; set; }

        [JsonPropertyName("maximum")]
        public int Maximum { get; set; }
    }
}
