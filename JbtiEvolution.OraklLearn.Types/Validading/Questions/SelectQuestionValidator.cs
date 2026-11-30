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

             // Single choice list
             Answers = [
                 {
                     Text = "Valid answer",
                     IsValid = true,
                     Index = 1
                 },
                 {
                     Text = "Invalid answer 1",
                     IsValid = false,
                     Index = 2
                 },
                 {
                      ... more invalid 
                 }
             ]
         }             
     */

    public class SelectQuestionValidator : QuestionValidatorBase
    {
        public SelectQuestionValidator() : base(ExamQuestionTypes.Select)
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
                    MinimumWarning = 5,
                    Maximum = 80,
                    MaximumWarning = 55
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
