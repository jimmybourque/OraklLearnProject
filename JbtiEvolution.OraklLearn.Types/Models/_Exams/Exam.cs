using JbtiEvolution.OraklLearn.Types.ContentRevisionComparing;
using JbtiEvolution.OraklLearn.Types.Validading;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    [DebuggerDisplay("Count={Questions.Count}")]
    public class Exam : ContentRevision
    {
        [SwaggerSchema("The unique ID of the exam.")]
        [JsonPropertyOrder(0)]
        [JsonPropertyName("eid")]
        [ComparingDisplayName(nameof(ComparingDisplay.Eid), typeof(ComparingDisplay))]
        public Guid Eid { get; set; }

        [SwaggerSchema("The book ID of the exam.")]
        [JsonPropertyOrder(1)]
        [JsonPropertyName("bid")]
        [ComparingDisplayName(nameof(ComparingDisplay.Bid), typeof(ComparingDisplay))]
        public Guid Bid { get; set; }

        [SwaggerSchema("The date the exam was generated.")]
        [JsonPropertyName("date")]
        [MaxLength(50)]
        [ComparingDisplayName(nameof(ComparingDisplay.Date), typeof(ComparingDisplay))]
        public DateTime? Date { get; set; }

        [SwaggerSchema("The title of the exam.")]
        [JsonPropertyOrder(2)]
        [JsonPropertyName("title")]
        [MaxLength(300)]
        [ComparingDisplayName(nameof(ComparingDisplay.Title), typeof(ComparingDisplay))]
        public string Title { get; set; }

        [SwaggerSchema("The set of questions in the exam. Go to namespace JbtiEvolution.OraklLearn.Types.Validading to read Question Schemas")]
        [JsonPropertyOrder(3)]
        [JsonPropertyName("questions")]
        [ComparingDisplayName(nameof(ComparingDisplay.Questions), typeof(ComparingDisplay))]
        public List<ExamQuestion> Questions { get; set; } = [];

        [SwaggerSchema("Define the weighting points for each question type.")]
        [JsonPropertyOrder(6)]
        [JsonPropertyName("scores")]
        [ComparingDisplayName(nameof(ComparingDisplay.Scores), typeof(ComparingDisplay))]
        public ExamScores? Scores { get; set; }

        [SwaggerSchema("Specify whether the user must have a time limit to answer the questions, " +
            "if it is optional, or if there will be no mandatory countdown. Accepted values " +
            $"are {ExamSettings.CountdownOptionValuesString}.")]
        [JsonPropertyName("countdownOption")]
        [ComparingDisplayName(nameof(ComparingDisplay.CountdownOption), typeof(ComparingDisplay))]
        public string? CountdownOption { get; set; }

        [SwaggerSchema("The number of minutes allowed for the user to complete the exam. " +
            "The countdown may be optional based on the CountdownOption value. " +
            $"Accepted values are {ExamSettings.CountdownValuesString}.")]
        [JsonPropertyName("countdownMinutes")]
        [ComparingDisplayName(nameof(ComparingDisplay.CountdownMinutes), typeof(ComparingDisplay))]
        public int CountdownMinutes { get; set; }

        [SwaggerSchema("The language of the content.")]
        [JsonPropertyName("language")]
        [ComparingDisplayName(nameof(ComparingDisplay.Language), typeof(ComparingDisplay))]
        public string Language { get; set; }
    }

    [SwaggerSchema("Go to namespace JbtiEvolution.OraklLearn.Types.Validading to read Question Schemas")]
    [DebuggerDisplay("[{Kind}] {QuestionText}")]
    public class ExamQuestion
    {
        [SwaggerSchema("Used by the exam editor only")]
        [JsonPropertyName("eTag")]
        [ComparingIgnore]
        public string? ETag { get; set; }

        [SwaggerSchema("Used by the exam reviewer only")]
        [JsonPropertyName("bid")]
        [ComparingDisplayName(nameof(ComparingDisplay.Bid), typeof(ComparingDisplay))]
        public Guid? Bid { get; set; }

        [JsonPropertyName("questionKind")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionKind), typeof(ComparingDisplay))]
        public string? Kind { get; set; }

        [JsonPropertyName("questionText")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionText), typeof(ComparingDisplay))]
        public string? QuestionText { get; set; }

        [JsonPropertyName("answers")]
        [ComparingDisplayName(nameof(ComparingDisplay.Collection), typeof(ComparingDisplay))]
        public List<ExamQuestionAnswer> Answers { get; set; } = [];

        [JsonPropertyName("index")]
        [ComparingIgnore]
        public int? Index { get; set; }

        [JsonPropertyName("sectionIndex")]
        [ComparingDisplayName(nameof(ComparingDisplay.SectionIndex), typeof(ComparingDisplay))]
        public int? SectionIndex { get; set; }

        [JsonPropertyName("sectionName")]
        [ComparingDisplayName(nameof(ComparingDisplay.Title), typeof(ComparingDisplay))]
        public string? SectionName { get; set; }

        [JsonPropertyName("chapterIndex")]
        [ComparingDisplayName(nameof(ComparingDisplay.ChapterIndex), typeof(ComparingDisplay))]
        public int ChapterIndex { get; set; }

        [JsonPropertyName("chapterName")]
        [ComparingDisplayName(nameof(ComparingDisplay.Title), typeof(ComparingDisplay))]
        public string? ChapterName { get; set; }

        [JsonPropertyName("explanation")]
        [ComparingDisplayName(nameof(ComparingDisplay.Explanation), typeof(ComparingDisplay))]
        public string? Explanation { get; set; }

        [JsonPropertyName("correction")]
        [ComparingDisplayName(nameof(ComparingDisplay.Correction), typeof(ComparingDisplay))]
        public string? Correction { get; set; }

        [JsonPropertyName("affirmation")]
        [ComparingDisplayName(nameof(ComparingDisplay.Affirmation), typeof(ComparingDisplay))]
        public string? Affirmation { get; set; }

        [JsonPropertyName("phrase")]
        [ComparingDisplayName(nameof(ComparingDisplay.Phrase), typeof(ComparingDisplay))]
        public string? Phrase { get; set; }

        [JsonPropertyName("references")]
        [ComparingDisplayName(nameof(ComparingDisplay.References), typeof(ComparingDisplay))]
        public List<string>? References { get; set; }

        /// <summary>
        /// Used by the exam editor to identify matrix categories.
        /// </summary>
        [JsonPropertyName("referencesETag")]
        [ComparingIgnore]

        public List<ExamQuestionReference>? ReferencesETag { get; set; }

        /// <summary>
        /// Used by the exam editor and the session caching
        /// </summary>
        [JsonPropertyName("muted")]
        [ComparingIgnore]
        public bool Muted { get; set; }

        /// <summary>
        /// Used by the exam editor and the session caching
        /// </summary>
        [JsonPropertyName("flagged")]
        [ComparingIgnore]
        public bool Flagged { get; set; }

        /// <summary>
        /// Used by the exam editor and the session caching
        /// </summary>
        [JsonPropertyName("toReview")]
        [ComparingIgnore]
        public bool ToReview { get; set; }

        /// <summary>
        /// Score level evaluated by the website: 2 = correct, 1 = partially correct, 0 = failed.
        /// </summary>
        [JsonPropertyName("scoreLevel")]
        [ComparingDisplayName(nameof(ComparingDisplay.Score), typeof(ComparingDisplay))]
        public int? ScoreLevel { get; set; }

        [JsonIgnore]
        public ExamQuestionTypes KindEnum
        {
            get
            {
                if (Enum.TryParse(Kind, true, out ExamQuestionTypes value))
                    return value;

                return ExamQuestionTypes.Undefined;
            }
        }

        public bool IsValid() => ValidatorFactory.GetInstance(KindEnum).Validate(this);
    }

    public enum ExamQuestionTypes
    {
        Undefined = 0,
        Choices = 1,
        YesNo = 2,
        Text = 3,
        Select = 4,
        WordBox = 5,
        FindError = 6,
        LineLink = 7,
        MatrixCategory = 8,
        Flow = 9,
        Scrambled = 10,
        Intruder = 11
    }

    [SwaggerSchema("Go to namespace JbtiEvolution.OraklLearn.Types.Validading to read Question Schemas")]
    [DebuggerDisplay("{Text}, {IsValid}")]
    public class ExamQuestionAnswer
    {
        /// <summary>
        /// Used by the exam editor
        /// </summary>
        [JsonPropertyName("eTag")]
        [ComparingIgnore]
        public string? ETag { get; set; }

        [JsonPropertyName("answerText")]
        [ComparingDisplayName(nameof(ComparingDisplay.AnswerText), typeof(ComparingDisplay))]
        public string? Text { get; set; }

        [JsonPropertyName("isValid")]
        [ComparingDisplayName(nameof(ComparingDisplay.AnswerIsRight), typeof(ComparingDisplay))]
        public bool IsValid { get; set; }

        [JsonPropertyName("index")]
        [ComparingIgnore]
        public int? Index { get; set; }

        [JsonPropertyName("reference")]
        [ComparingDisplayName(nameof(ComparingDisplay.Reference), typeof(ComparingDisplay))]
        public string? Reference { get; set; }

        [JsonPropertyName("phrase")]
        [ComparingDisplayName(nameof(ComparingDisplay.Phrase), typeof(ComparingDisplay))]
        public string? Phrase { get; set; }

        [JsonPropertyName("references")]
        [ComparingDisplayName(nameof(ComparingDisplay.References), typeof(ComparingDisplay))]
        public List<string>? References { get; set; }
    }

    public class ExamQuestionReference
    {
        [JsonPropertyName("eTag")]
        [ComparingIgnore]
        public string? ETag { get; set; }

        [JsonPropertyName("value")]
        [ComparingDisplayName(nameof(ComparingDisplay.Value), typeof(ComparingDisplay))]
        public string? Value { get; set; }
    }

    public class ExamScores
    {
        [JsonPropertyName("select")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionSelect), typeof(ComparingDisplay))]
        public int Select { get; set; }

        [JsonPropertyName("yesno")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionYesNo), typeof(ComparingDisplay))]
        public int YesNo { get; set; }

        [JsonPropertyName("text")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionText), typeof(ComparingDisplay))]
        public int Text { get; set; }

        [JsonPropertyName("choices")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionChoices), typeof(ComparingDisplay))]
        public int Choices { get; set; }

        [JsonPropertyName("wordbox")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionWordBox), typeof(ComparingDisplay))]
        public int WordBox { get; set; }

        [JsonPropertyName("finderror")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionFindError), typeof(ComparingDisplay))]
        public int FindError { get; set; }

        [JsonPropertyName("linelink")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionLineLink), typeof(ComparingDisplay))]
        public int LineLink { get; set; }

        [JsonPropertyName("matrixcategory")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionMatrixCategory), typeof(ComparingDisplay))]
        public int MatrixCategory { get; set; }

        [JsonPropertyName("flow")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionFlow), typeof(ComparingDisplay))]
        public int Flow { get; set; }

        [JsonPropertyName("scrambled")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionScrambled), typeof(ComparingDisplay))]
        public int Scrambled { get; set; }

        [JsonPropertyName("intruder")]
        [ComparingDisplayName(nameof(ComparingDisplay.QuestionIntruder), typeof(ComparingDisplay))]
        public int Intruder { get; set; }
    }
}
