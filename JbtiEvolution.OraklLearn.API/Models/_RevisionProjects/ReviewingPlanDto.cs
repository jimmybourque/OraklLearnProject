using JbtiEvolution.OraklLearn.Core;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ReviewingPlanDto
    {
        protected readonly static JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        internal static ReviewingPlanDto Clone(ReviewingPlan plan)
        {
            // Clone the internal summary instance. Serialization will ignore unpublished properties.
            return JsonTool.Copy<ReviewingPlanDto, ReviewingPlan>(plan)!;
        }


        [SwaggerSchema("A mention is a user message that motivates continued engagement and is tailored to the user's score.")]
        [JsonPropertyName("mention")]
        public string Mention { get; set; }

        [SwaggerSchema("The list of chapters returned to the user for review, tailored from previous sessions to enhance understanding.")]
        [JsonPropertyName("reviewChapters")]
        public List<ChapterReviewBookItemDto> ReviewChapters { get; set; }

        [SwaggerSchema("The list of chapters and sections mastered by the user based on previous sessions.")]
        [JsonPropertyName("masteryChapters")]
        public List<ChapterMasteryItemDto> MasteryChapters { get; set; }
    }


    public class ChapterReviewBookItemDto
    {

        [SwaggerSchema("Unique identifier of the book related to the chapter for review.")]
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [SwaggerSchema("The book's title.")]
        [JsonPropertyName("title")]
        public string Title { get; set; }

        [SwaggerSchema("The list of chapters for review.")]
        [JsonPropertyName("chapters")]
        public List<ChapterReviewChapterItemDto> Chapters { get; set; }

        [SwaggerSchema("The incorrect rate related to all chapters in the list.")]
        [JsonPropertyName("incorrectRate")]
        public decimal IncorrectRate { get; set; }
    }

    public class ChapterReviewChapterItemDto
    {
        [SwaggerSchema("The related chapter index of the recommendation to review.")]
        [JsonPropertyName("index")]
        public int Index { get; set; }

        [SwaggerSchema("The related chapter title of the recommendation to review.")]
        [JsonPropertyName("title")]
        public string? Title { get; set; }
    }

    public class ChapterMasteryItemDto
    {
        [SwaggerSchema("Unique identifier of the book related to the mastery chapter.")]
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [SwaggerSchema("The index of the section mastered by the user.")]
        [JsonPropertyName("sectionIndex")]
        public int? SectionIndex { get; set; }

        [SwaggerSchema("The index of the chapter mastered by the user.")]
        [JsonPropertyName("chapterIndex")]
        public int ChapterIndex { get; set; }

        [SwaggerSchema("The book's title.")]
        [JsonPropertyName("bookTitle")]
        public string? BookTitle { get; set; }
    }
}
