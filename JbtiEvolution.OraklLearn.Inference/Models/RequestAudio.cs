using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Inference.Models
{
    public class RequestAudio
    {
        [JsonPropertyName("voice")]
        public required string Voice { get; set; }

        [JsonPropertyName("model")]
        public required string Model { get; set; }

        [JsonPropertyName("input")]
        public required string Input { get; set; }
    }
}
