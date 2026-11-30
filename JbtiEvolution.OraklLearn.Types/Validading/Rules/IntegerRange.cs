using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    [DebuggerDisplay("Minimum={Minimum}, Maximum={Maximum}")]
    public class IntegerRange
    {
        [Obsolete("For serialiation only", true)]
#pragma warning disable CS8618
        public IntegerRange() { }
#pragma warning restore CS8618


        public IntegerRange(int minimum, int maximum)
        {
            Minimum = minimum; 
            Maximum = maximum;
        }

        [JsonPropertyName("minimum")]
        public int Minimum { get; set; }

        [JsonPropertyName("maximum")]
        public int Maximum { get; set; }
    }
}
