using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    [DebuggerDisplay("Minimum={Minimum}, Warning={Warning}, Maximum={Maximum}")]
    public class TextLength
    {
        [JsonPropertyName("label")]
        public required string Label { get; set; }

        [JsonPropertyName("minimum")]
        public required int Minimum { get; set; }

        [JsonPropertyName("minimumWarning")]
        public int? MinimumWarning { get; set; }

        [JsonPropertyName("maximumWarning")]
        public int? MaximumWarning { get; set; }

        [JsonPropertyName("maximum")]
        public int Maximum { get; set; }
    }
}
