using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class RevisionSession
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; }

        [JsonPropertyName("startedDate")]
        public DateTime StartedDate { get; set; }

        [JsonPropertyName("endedDate")]
        public DateTime? EndedDate { get; set; }

        [JsonPropertyName("successRate")]
        public int? SuccessRate { get; set; }

        /// <summary>
        /// This property is provided on session creation, getting the session, and 
        /// updating question answers.
        /// </summary>
        [JsonPropertyName("questionsBlock")]
        public RevisionProjectQuestionsBlock? QuestionsBlock { get; set; }

        [JsonPropertyName("unifiedQuestionSet")]
        public List<QuestionForeignKey>? UnifiedQuestionSet { get; set; }
    }

    [DebuggerDisplay("Exam={ExamIndex}, Question={QuestionIndex}, Answered={Answered}, ScoreLevel={ScoreLevel}")]
    public class QuestionForeignKey
    {
        [JsonPropertyName("examIndex")]
        public int ExamIndex { get; set; }

        [JsonPropertyName("questionIndex")]
        public int QuestionIndex { get; set; }

        [JsonPropertyName("answered")]
        public bool Answered { get; set; }

        [JsonPropertyName("presentedIndex")]
        public int PresentedIndex { get; set; }

        [JsonPropertyName("scoreLevel")]
        public int ScoreLevel { get; set; }

        [JsonIgnore]
        public bool IsCorrect { get { return ScoreLevel == RevisionQuestionKpiHistory.SCORE_LEVEL_CORRECT; } }

        [JsonIgnore]
        public bool IsPartialyCorrect { get { return ScoreLevel == RevisionQuestionKpiHistory.SCORE_LEVEL_PARTIALY_CORRECT; } }

        [JsonIgnore]
        public bool IsIncorrect { get { return ScoreLevel == RevisionQuestionKpiHistory.SCORE_LEVEL_INCORRECT || IsSkipped; } }

        [JsonIgnore]
        public bool IsSkipped { get { return ScoreLevel == RevisionQuestionKpiHistory.SCORE_LEVEL_SKIPPED; } }
    }
}
