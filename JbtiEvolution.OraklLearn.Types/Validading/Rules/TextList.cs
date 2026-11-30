using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    [DebuggerDisplay("Text[{Text}], Array={[Array]}")]
    public class TextList
    {

        [JsonPropertyName("text")]
        public required TextLength Text { get; set; }

        [JsonPropertyName("range")]
        public required Range Range { get; set; }
    }
}
