using System.Diagnostics;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    [DebuggerDisplay("Type={Type}")]
    public class ExamQuestionSchema
    {
        [JsonPropertyName("kind")]
        public required string Kind { get; set; }

        [JsonPropertyName("questionText")]
        public required TextLength? QuestionText { get; set; }

        [JsonPropertyName("explanation")]
        public required TextLength? Explanation { get; set; }

        [JsonPropertyName("answers")]
        public ExamQuestionAnswerRule? Answers { get; set; }

        [JsonPropertyName("correction")]
        public TextLength? Correction { get; set; }

        [JsonPropertyName("affirmation")]
        public TextLength? Affirmation { get; set; }

        [JsonPropertyName("phrase")]
        public TextLength? Phrase { get; set; }

        [JsonPropertyName("reference")]
        public TextLength? Reference { get; set; }

        [JsonPropertyName("references")]
        public TextList? References { get; set; }

        [JsonPropertyName("sectionIndex")]
        public IntegerRange? SectionIndex { get; set; }

        [JsonPropertyName("sectionName")]
        public TextLength? SectionName { get; set; }

        [JsonPropertyName("chapterIndex")]
        public IntegerRange? ChapterIndex { get; set; }

        [JsonPropertyName("chapterName")]
        public TextLength? ChapterName { get; set; }
    }

    public class ExamQuestionAnswerRule
    {
        [JsonPropertyName("range")]
        public required Range Range { get; set; }

        [JsonPropertyName("isValid")]
        public MarkingValidOffset? IsValid { get; set; }

        [JsonPropertyName("answerText")]
        public required TextLength Text { get; set; }

        [JsonPropertyName("reference")]
        public TextLength? Reference { get; set; }

        [JsonPropertyName("phrase")]
        public TextLength? Phrase { get; set; }

        [JsonPropertyName("references")]
        public TextList? References { get; set; }
    }
}
