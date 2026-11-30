using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    /*      
        Properties usage definition

        {
            QuestionKind = "intruder",

            // Question and answer explanation
            QuestionText = "Text of the question",
            Explanation = "Explanation of the valid and invalid values",

            // Choice list having an intruder
            Answers = [
                {
                    Text = "Not related to the question",
                    IsValid = true, // Intruder
                    Index = 1
                },
                {
                    Text = "Related to the question 1",
                    IsValid = false, // Not the intruder
                    Index = 2
                },
                {
                   ... more related values to the question
                }
            ]
        }             
    */

    public class IntruderQuestionValidator : QuestionValidatorBase
    {
        public IntruderQuestionValidator() : base(ExamQuestionTypes.Intruder)
        {
            Schema.Answers = new()
            {
                Range = new()
                {
                    Label = QuestionValidation.Choice,
                    Minimum = 4,
                    Maximum = 6
                },
                Text = new()
                {
                    Label = QuestionValidation.Choice,
                    Minimum = 1,
                    Maximum = 70,
                    MaximumWarning = 40
                },
                IsValid = new()
                {
                    Label = QuestionValidation.Choice,
                    Valid = new IntegerRange(1, 1)
                }
            };
        }
    }
}
