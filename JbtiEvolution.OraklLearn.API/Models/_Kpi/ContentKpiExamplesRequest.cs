using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ContentKpiExamplesRequest
    {
        [SwaggerSchema("The text used to report the KPI value.")]
        [JsonPropertyName("content")]
        public string Content { get; set; }

        [SwaggerSchema("The measure obtained by analyzing the content property.")]
        [JsonPropertyName("measure")]
        public ContentKpiMeasureDto Measure { get; set; }
    }
}
