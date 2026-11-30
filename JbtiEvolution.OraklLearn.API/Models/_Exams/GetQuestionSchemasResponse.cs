using JbtiEvolution.OraklLearn.Types.Validading;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class GetQuestionSchemasResponse
    {
        [JsonPropertyName("questions")]
        public ExamQuestionSchema[] Questions { get; set; }
    }
}
