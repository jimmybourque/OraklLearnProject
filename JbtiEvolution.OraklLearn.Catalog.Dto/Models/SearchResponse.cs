using JbtiEvolution.OraklLearn.Types.Models;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Catalog.Dto.Models
{
    public class SearchResponse
    {
        [JsonPropertyName("items")]
        public CatalogSearchItem[] Items { get; set; } = [];
        [JsonPropertyName("nextCursor")]
        public string? NextCursor { get; set; }
        [JsonPropertyName("approximateTotal")]
        public int ApproximateTotal { get; set; }
        [JsonPropertyName("facets")]
        public Dictionary<string, CatalogFacet[]> Facets { get; set; } = [];
        [JsonPropertyName("appliedQuery")]
        public CatalogSearchRequest? AppliedQuery { get; set; }

        [JsonPropertyOrder(0)]
        [JsonPropertyName("books")]
        public BookIndexEntry[] Books { get; set; }

        [JsonPropertyOrder(1)]
        [JsonPropertyName("exams")]
        public ExamIndexEntry[] Exams { get; set; }
    }
}
