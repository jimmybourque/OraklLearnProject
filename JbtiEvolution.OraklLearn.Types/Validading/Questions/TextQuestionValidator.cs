using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    /*      
        Properties usage definition

        {
            QuestionKind = "text",

            // Question and answer explanation
            QuestionText = "Quick definition of the word",
            Explanation = "Explanation of the text signification",

            // The word to write in the textbox
            Correction = "word"
        }             
    */

    public class TextQuestionValidator : QuestionValidatorBase
    {
        public TextQuestionValidator() : base(ExamQuestionTypes.Text)
        {
            Schema.Correction = new()
            {
                Label = QuestionValidation.Word,
                Minimum = 3,
                Maximum = 30
            };
        }
    }
}
