using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    [DebuggerDisplay("Sections={Sections.Count}")]
    public class BookStructure
    {
        [JsonPropertyName("sections")]
        public List<BookStructureSection> Sections { get; set; } = [];

        [JsonPropertyName("title")]
        public string? Title { get; set; }
    }

    [DebuggerDisplay("{Title}, Chapters={Chapters.Count}")]
    public class BookStructureSection
    {
        [JsonPropertyName("title")]
        public required string Title { get; set; }

        [JsonPropertyName("chapters")]
        public List<BookStructureChapter> Chapters { get; set; } = [];

        [JsonIgnore]
        public int? Index { get; set; }

        [JsonIgnore]
        public string TaskId => $"SEC{Index.GetValueOrDefault().ToString().PadLeft(3, '0')}";
    }

    [DebuggerDisplay("{Title}, RelatedContents={RelatedContents.Count}")]
    public class BookStructureChapter
    {
        [JsonPropertyName("title")]
        public required string Title { get; set; }

        [JsonPropertyName("relatedContents")]
        public List<string> RelatedContents { get; set; } = [];
    }
}
