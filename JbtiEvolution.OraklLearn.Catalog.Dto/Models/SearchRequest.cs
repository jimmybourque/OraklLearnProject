using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Catalog.Dto.Models
{
    public class CatalogSearchRequest
    {
        [JsonPropertyOrder(0)]
        [JsonPropertyName("query")]
        [MaxLength(250)]
        public string? Query { get; set; }

        // Kept as an alias so existing clients posting { keywords: ... } keep working.
        [JsonPropertyName("keywords")]
        [MaxLength(250)]
        public string? Keywords { get => Query; set => Query = value; }

        public string[]? Kinds { get; set; }
        public string[]? Languages { get; set; }
        public string[]? Authors { get; set; }
        public string[]? Tags { get; set; }
        public bool? HasAudio { get; set; }
        public DateTime? PublishedFrom { get; set; }
        public DateTime? PublishedTo { get; set; }
        public int? MinReadingMinutes { get; set; }
        public int? MaxReadingMinutes { get; set; }
        public string? Sort { get; set; } = "relevance";
        [Range(1, 100)]
        public int PageSize { get; set; } = 10;
        public string? Cursor { get; set; }
    }

    public class SearchRequest : CatalogSearchRequest { }
}
