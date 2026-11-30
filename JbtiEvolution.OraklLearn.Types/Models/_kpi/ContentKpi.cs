using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ContentKpi
    {
        [JsonPropertyName("measures")]
        public List<ContentKpiMeasure> Measures { get; set; } = [];
    }

    public class ContentKpiMeasure
    {
        [JsonPropertyName("categoryId")]
        public int CategoryId { get; set; }

        [JsonPropertyName("categoryName")]
        public string CategoryName { get; set; }

        [JsonPropertyName("severity")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public ContentKpiSeverity Severity { get; set; }

        [JsonPropertyName("description")]
        public string Description { get; set; }

        [JsonPropertyName("recommendation")]
        public string Recommendation { get; set; }

        [JsonPropertyName("catalog")]
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public KpiCatalog Catalog { get; set; }
    }

    public enum ContentKpiSeverity
    {
        Good = 0,
        Minor = 1,
        Moderate = 2,
        Major = 3
    }

    public enum KpiCatalog
    {
        TextQualityCriteria = 0,
        ReadabilityIndices = 1,
        LegalAspects = 2,
        TruthFacets = 3,
        Markdown = 4
    }
}
