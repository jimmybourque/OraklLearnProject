using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class RevisionProjectQuestionsBlock
    {
        [JsonPropertyName("questionCount")]
        public int QuestionCount { get; set; }

        [JsonPropertyName("progressValue")]
        public int ProgressValue { get; set; }

        [JsonPropertyName("questions")]
        public List<ExamQuestion> Questions { get; set; } = [];
    }
}
