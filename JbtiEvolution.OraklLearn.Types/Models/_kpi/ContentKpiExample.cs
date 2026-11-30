using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ContentKpiExamples
    {
        [JsonPropertyName("examples")]
        public ContentKpiExample[] Examples { get; set; }
    }


    public class ContentKpiExample
    {
        [JsonPropertyName("example")]
        public string Example { get; set; }

        [JsonPropertyName("recommendation")]
        public string Recommendation { get; set; }
    }
}
