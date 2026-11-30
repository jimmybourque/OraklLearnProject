using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class RevisionSessionDto
    {
        [SwaggerSchema("The unique identifier for the session.")]
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [SwaggerSchema("Only one session can be active at any given time.")]
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; }

        [SwaggerSchema("The percentage of successfully answered questions included in the session.")]
        [JsonPropertyName("successRate")]
        public int? SuccessRate { get; set; }

        [SwaggerSchema("The date when the session was started by the user.")]
        [JsonPropertyName("startedDate")]
        public DateTime StartedDate { get; set; }

        [SwaggerSchema("The date when the session ended by the user.")]
        [JsonPropertyName("endedDate")]
        public DateTime? EndedDate { get; set; }

        [SwaggerSchema("A few questions for the user. This property is provided on session creation, getting the session, and updating question answers.")]
        [JsonPropertyName("questionsBlock")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public RevisionProjectQuestionsBlock? QuestionsBlock { get; set; }

        /// <summary>
        /// Clone the internal project session. Serialization will ignore unpublished properties.
        /// </summary>
        public static RevisionSessionDto Clone(RevisionSession session)
        {
            return JsonTool.Copy<RevisionSessionDto, RevisionSession>(session)!;
        }
    }
}
