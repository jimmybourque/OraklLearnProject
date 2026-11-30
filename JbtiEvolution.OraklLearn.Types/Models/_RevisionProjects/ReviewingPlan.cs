using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ReviewingPlan
    {
        [JsonPropertyName("mention")]
        public string Mention { get; set; }

        [JsonPropertyName("reviewChapters")]
        public List<ChapterReviewBookItem>? ReviewChapters { get; set; }

        [JsonPropertyName("masteryChapters")]
        public List<ChapterMasteryItem>? MasteryChapters { get; set; }
    }

    public class ChapterReviewBookItem
    {
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("chapters")]
        public List<ChapterReviewChapterItem> Chapters { get; set; }

        [JsonPropertyName("incorrectRate")]
        public decimal IncorrectRate { get; set; }
    }

    public class ChapterReviewChapterItem
    {
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [JsonPropertyName("title")]
        public string? Title { get; set; }

        [JsonPropertyName("count")]
        public int Count { get; set; }
    }

    public class ChapterMasteryItem
    {
        public Guid Bid { get; set; }
        public int? SectionIndex { get; set; }
        public int ChapterIndex { get; set; }
        public string? BookTitle { get; set; }
    }
}
