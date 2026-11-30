using Swashbuckle.AspNetCore.Annotations;
using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class RevisionProjectCollection
    {
        [JsonPropertyName("items")]
        public List<RevisionProjectItem> Items { get; set; } = [];

        [JsonPropertyName("maxExamsCountPolicy")]
        public int MaxExamsCountPolicy { get; set; }
    }

    public class RevisionProjectItem
    {
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("date")]
        public DateTime Date { get; set; }

        [JsonPropertyName("exams")]
        public List<RevisionProjectItemExam> Exams { get; set; } = [];

        [JsonPropertyName("sessions")]
        public List<RevisionSession> Sessions { get; set; } = [];

        [JsonPropertyName("answerWeights")]
        public List<ExamScores> AnswerWeights { get; set; } = [];

        [JsonPropertyName("questionsKpi")]
        public List<RevisionQuestionKpi> QuestionsKpi { get; set; } = [];

        [JsonPropertyName("successRate")]
        public int SuccessRate { get; set; }

        [JsonPropertyName("effortLevel")]
        public int EffortLevel { get; set; }

        [JsonPropertyName("mentions")]
        public RevisionProjetMentions Mentions { get; set; }

        /// <summary>
        /// Used only while loading the list of projects.
        /// </summary>
        [JsonPropertyName("reviewChapters")]
        public List<ChapterReviewBookItem>? ReviewChapters { get; set; }

        [JsonPropertyName("books")]
        public List<RevisionBookHolder> Books { get; set; }
    }


    public class RevisionProjetMentions
    {
        /// <summary>
        /// Names of persons and enterprises already used within mention texts.
        /// </summary>
        [SwaggerSchema("historyEntities")]
        public List<string> HistoryEntities { get; set; } = [];

        /// <summary>
        /// Text's ID given to the user in the past.
        /// </summary>
        [SwaggerSchema("historyTextIds")]
        public List<int> HistoryTextIds { get; set; } = [];
    }


    [DebuggerDisplay("Exam={ExamIndex}, Question={QuestionIndex}, Histories={History.Count}")]
    public class RevisionQuestionKpi
    {
        [JsonPropertyName("examIndex")]
        public int ExamIndex { get; set; }

        [JsonPropertyName("questionIndex")]
        public int QuestionIndex { get; set; }

        [JsonPropertyName("history")]
        public List<RevisionQuestionKpiHistory> History { get; set; } = [];
    }


    [DebuggerDisplay("Date={Date.ToShortDateString()}, ScoreLevel={ScoreLevel}, Bucket={Bucket}")]
    public class RevisionQuestionKpiHistory
    {
        public const int SCORE_LEVEL_CORRECT = 2;
        public const int SCORE_LEVEL_PARTIALY_CORRECT = 1;
        public const int SCORE_LEVEL_INCORRECT = 0;
        public const int SCORE_LEVEL_SKIPPED = -1;

        [JsonPropertyName("date")]
        public DateTime Date { get; set; }

        [JsonPropertyName("scoreLevel")]
        public int ScoreLevel { get; set; }

        [JsonPropertyName("bucket")]
        public int Bucket { get; set; }

        [JsonIgnore]
        public bool IsCorrect { get { return ScoreLevel == SCORE_LEVEL_CORRECT; } }

        [JsonIgnore]
        public bool IsPartialyCorrect { get { return ScoreLevel == SCORE_LEVEL_PARTIALY_CORRECT; } }

        [JsonIgnore]
        public bool IsIncorrect { get { return ScoreLevel == SCORE_LEVEL_INCORRECT || IsSkipped; } }

        [JsonIgnore]
        public bool IsSkipped { get { return ScoreLevel == SCORE_LEVEL_SKIPPED; } }
    }

    public class RevisionProjectItemExam
    {
        [JsonPropertyName("eid")]
        public Guid Eid { get; set; }

        [JsonPropertyName("bid")]
        public Guid Bid { get; set; }

        [JsonPropertyName("title")]
        public string Title { get; set; }

        [JsonPropertyName("date")]
        public DateTime Date { get; set; }

        [JsonPropertyName("version")]
        public int Version { get; set; }

        [JsonPropertyName("questions")]
        public List<ExamQuestion> Questions { get; set; } = [];
    }
}
