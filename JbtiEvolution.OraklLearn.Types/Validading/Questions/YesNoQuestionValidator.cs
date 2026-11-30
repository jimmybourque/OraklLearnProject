using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    /*      
        Properties usage definition

        {
            QuestionKind = "yesno",

            // Question and answer explanation
            QuestionText = "Text of the question",
            Explanation = "Explanation of the correct answer",

            // Multiple choices list
            Answers = [
                {
                    Text = "Correct answer",
                    IsValid = true,
                    Index = 1
                },
                {
                    Text = "Incorect answer",
                    IsValid = false,
                    Index = 2
                },
            ]
        }             
    */

    public class YesNoQuestionValidator : QuestionValidatorBase
    {
        public YesNoQuestionValidator() : base(ExamQuestionTypes.YesNo)
        {
            Schema.Answers = new()
            {
                Range = new()
                {
                    Label = QuestionValidation.Choice,
                    Minimum = 2,
                    Maximum = 2
                },
                Text = new()
                {
                    Label = QuestionValidation.Choice,
                    Minimum = 1,
                    Maximum = 10
                },
                IsValid = new()
                {
                    Label = QuestionValidation.Choice,
                    Valid = new IntegerRange(1, 1),
                    Invalid = new IntegerRange(1, 1)
                }
            };
        }
    }
}
