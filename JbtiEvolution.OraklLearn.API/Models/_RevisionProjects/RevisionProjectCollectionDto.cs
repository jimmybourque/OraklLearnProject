using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class RevisionProjectCollectionDto
    {
        [SwaggerSchema("The user's collection of revision projects.")]
        [JsonPropertyName("items")]
        public List<RevisionProjectItemDto> Items { get; set; } = [];

        [SwaggerSchema("The maximum number of exams that can be included in a project.")]
        [JsonPropertyName("MaxExamsCountPolicy")]
        public int MaxExamsCountPolicy { get; set; }

        internal static RevisionProjectCollectionDto Clone(RevisionProjectCollection collection)
        {
            // Clone the internal collection structure. Serialization will ignore unpublished properties.
            var options = new JsonSerializerOptions() { PropertyNameCaseInsensitive = true };
            var obj = JsonTool.Copy<RevisionProjectCollectionDto, RevisionProjectCollection>(collection)!;

            for (int i = 0; i < collection.Items.Count; i++)
            {
                var srcItem = collection.Items[i];
                var dstItem = obj.Items[i];

                // Keep only the top 2 chapters for review.
                if (srcItem.ReviewChapters != null)
                {
                    dstItem.ReviewChapterTitles = srcItem.ReviewChapters
                        .SelectMany(book => book.Chapters)
                        .Take(2)
                        .Select(chapter => chapter.Title)
                        .ToArray()!;
                }
                else
                    srcItem.ReviewChapters = [];
            }

            return obj;
        }
    }

    public class RevisionProjectItemDto
    {
        [SwaggerSchema("The project's unique identifier.")]
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [SwaggerSchema("The revision project name.")]
        [JsonPropertyName("name")]
        [MaxLength(300)]
        public string Name { get; set; }

        [SwaggerSchema("The date the project was created.")]
        [JsonPropertyName("date")]
        public DateTime Date { get; set; }

        [SwaggerSchema("The list of exams associated with the project.")]
        [JsonPropertyName("exams")]
        public List<RevisionProjectItemExamDto> Exams { get; set; } = [];

        [SwaggerSchema("The list of completed sessions and, if applicable, the active one.")]
        [JsonPropertyName("sessions")]
        public List<RevisionSessionDto> Sessions { get; set; } = [];

        [SwaggerSchema("The rate is determined based on the number of correct answers during the last sessions and evolves as you review.")]
        [JsonPropertyName("successRate")]
        public int SuccessRate { get; set; }

        [SwaggerSchema("The level of engagement influences the number of questions asked during a review session.")]
        [JsonPropertyName("effortLevel")]
        public int EffortLevel { get; set; }

        [SwaggerSchema("Top 2 chapter titles for review")]
        [JsonPropertyName("reviewChapterTitles")]
        public string[]? ReviewChapterTitles { get; set; }
    }


    public class RevisionProjectItemExamDto
    {
        [SwaggerSchema("The unique ID of the exam.")]
        [JsonPropertyName("eid")]
        public Guid Eid { get; set; }

        [SwaggerSchema("The book ID of the exam.")]
        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [SwaggerSchema("The exam title.")]
        [JsonPropertyName("title")]
        [MaxLength(300)]
        public string Title { get; set; }

        [SwaggerSchema("The date of the exam version associated with the project.")]
        [JsonPropertyName("date")]
        public DateTime Date { get; set; }
    }
}
