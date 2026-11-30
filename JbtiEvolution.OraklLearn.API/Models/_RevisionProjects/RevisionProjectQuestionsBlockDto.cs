using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class RevisionProjectQuestionsBlockDto
    {
        [SwaggerSchema("The total number of questions in the session")]
        [JsonPropertyName("questionCount")]
        public int QuestionCount { get; set; }

        [SwaggerSchema("The number of questions answered")]
        [JsonPropertyName("progressValue")]
        public int ProgressValue { get; set; }

        [SwaggerSchema("A few questions for the user.")]
        [JsonPropertyName("questions")]
        public List<ExamQuestion>? Questions { get; set; } = [];

        internal static RevisionProjectQuestionsBlockDto Clone(RevisionProjectQuestionsBlock flashcards)
        {
            // Clone the internal flashcards structure. Serialization will ignore unpublished properties.
            var options = new JsonSerializerOptions() { PropertyNameCaseInsensitive = true };
            return JsonTool.Copy<RevisionProjectQuestionsBlockDto, RevisionProjectQuestionsBlock>(flashcards)!;
        }

        /// <summary>
        /// Clone the DTO to internal flashcards structure. Serialization will ignore unpublished properties.
        /// </summary>
        internal RevisionProjectQuestionsBlock CloneFrom()
        {
            return JsonTool.Copy<RevisionProjectQuestionsBlock, RevisionProjectQuestionsBlockDto>(this)!;
        }
    }
}
