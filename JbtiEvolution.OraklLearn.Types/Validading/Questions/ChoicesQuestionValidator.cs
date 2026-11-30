using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    /*      
         Properties usage definition

         {
             QuestionKind = "choices",

             // Question and answer explanation
             QuestionText = "Text of the question",
             Explanation = "Explanation of each valid answer",

             // Multiple choices list
             Answers = [
                 {
                     Text = "Choice 1",

                     // Indicates if the choice is valid (should be checked)
                     IsValid = true/false,

                     Index = 1
                 },
                 {
                     ... //more choices
                     Index = 2
                 }
             ]
         }             
     */

    public class ChoicesQuestionValidator : QuestionValidatorBase
    {
       public ChoicesQuestionValidator() : base(ExamQuestionTypes.Choices)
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
                    Valid = new IntegerRange(2, 4)
                }
            };
        }
    }
}
