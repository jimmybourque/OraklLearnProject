using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    /*      
        Properties usage definition

        {
            QuestionKind = "scrambled",
            QuestionText = "Description of the scrambled word",
            Explanation = "Explanation of the clear text word",
            Correction = "word"
        }             
    */

    public class ScrambledQuestionValidator : QuestionValidatorBase
    {
        public ScrambledQuestionValidator() : base(ExamQuestionTypes.Scrambled)
        {
            Schema.Correction = new()
            {
                Label = QuestionValidation.Word,
                Minimum = 4,
                Maximum = 14
            };
        }
    }
}
