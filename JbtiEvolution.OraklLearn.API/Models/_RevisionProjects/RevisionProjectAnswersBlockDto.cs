using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class RevisionProjectAnswersBlockDto
    {
        [SwaggerSchema("Properties Answers and NoAnsweredIndex are exclusive. Only one can be filled, and one must be filled. " +
            "The answers will be saved and will no longer be returned to the user in the next question block.")]
        [JsonPropertyName("answers")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<ExamQuestion>? Answers { get; set; }

        [SwaggerSchema("Properties Answers and NoAnsweredIndex are exclusive. Only one can be filled, and one must be filled. " +
            "Providing the index list ensures that the service will not return them in the next question block.")]
        [JsonPropertyName("noAnsweredIndex")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<int>? NoAnsweredIndex { get; set; }

        internal RevisionProjectAnswersBlock CloneFrom()
        {
            // Clone the DTO to internal flashcards structure. Serialization will ignore unpublished properties.
            return JsonTool.Copy<RevisionProjectAnswersBlock, RevisionProjectAnswersBlockDto>(this)!;
        }
    }
}
