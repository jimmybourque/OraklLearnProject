using JbtiEvolution.OraklLearn.Generator;
using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    /*      
        Properties usage definition

        {
            QuestionKind = "select",

            // Question and answer explanation
            QuestionText = "Text of the question",
            Explanation = "Explanation of the valid answer",

            // Text including missing words
            Phrase = "Her [%] are so beautiful. The [%] girl is tall.",

            // Words with IsValid=true are defined in the same order to be filled into the sentence.
            Answers = [
                {
                    Text = "shoes",
                    IsValid = true,
                    Index = 1
                },
                {
                    Text = "beautiful",
                    IsValid = true,
                    Index = 2
                },
                {
                    Text = "sky",
                    IsValid = false,
                    Index = 3
                },
                {
                   ... more invalid answers
                }
            ]
        }             
    */

    public class WordboxQuestionValidator : QuestionValidatorBase
    {
        public WordboxQuestionValidator() : base(ExamQuestionTypes.WordBox)
        {
            Schema.Phrase = new()
            {
                Label = QuestionValidation.Phrase,
                Minimum = 50,
                Maximum = 800
            };

            Schema.Answers = new()
            {
                Range = new()
                {
                    Label = QuestionValidation.Word,
                    Minimum = 4,
                    Maximum = 7
                },
                Text = new()
                {
                    Label = QuestionValidation.Word,
                    Minimum = 2,
                    Maximum = 50
                },
                IsValid = new()
                {
                    Label = QuestionValidation.Word,
                    Valid = new IntegerRange(2, 4),
                    Invalid = new IntegerRange(2, 4)
                }
            };
        }

        protected override void ValidateCustom(ExamQuestion question)
        {
            // Incoherent configuration
            if (question.Phrase != null)
            {
                // Compares missing word from the text and number of words in answer list
                const string TAG = "[%]";
                int missingCount = Helpers.CountOccurrences(question.Phrase, TAG);
                if (MarkedValidCount(question) != missingCount)
                    AddFatal(question, string.Format(QuestionValidation.WordBox_InvalidTagCount, TAG));

                // Only one word per sentence is allowed
                string[] sentences = question.Phrase.Split('.');
                if (sentences.ToList().Any(s => Helpers.CountOccurrences(s, TAG) > 1))
                    AddFatal(question, string.Format(QuestionValidation.MatrixCategory_OneTagPerSentence, TAG));
            }
        }
    }
}