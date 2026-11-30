using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    [DebuggerDisplay("Valid=[{Valid}], Invalid=[{Invalid}]")]
    public class MarkingValidOffset
    {
        [JsonPropertyName("label")]
        public required string Label { get; set; }

        [JsonPropertyName("valid")]
        public IntegerRange? Valid { get; set; }

        [JsonPropertyName("invalid")]
        public IntegerRange? Invalid { get; set; }
    }
}
