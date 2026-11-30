using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    /*      
         Properties usage definition

         {
             QuestionKind = "flow",

             // Question and answer explanation
             QuestionText = "Text of the question",
             Explanation = "Explanation of the sequence of tasks/steps/etc.",

             // The correct order of the sequence
             Answers = [
                 {
                     Text = "Step 1",
                     Index = 1
                 },
                 {
                     Text = "Step 2",
                     Index = 2
                 },
                 {
                     ... more steps
                 }
             ]
         }             
     */

    public class FlowQuestionValidator : QuestionValidatorBase
    {
        public FlowQuestionValidator() : base(ExamQuestionTypes.Flow)
        {
            Schema.Answers = new()
            {
                Range = new()
                {
                    Label = QuestionValidation.StepUnit,
                    Minimum = 4,
                    Maximum = 7
                },
                Text = new()
                {
                    Label = QuestionValidation.StepUnit,
                    Minimum = 1,
                    Maximum = 100,
                    MaximumWarning = 70
                }
            };
        }
    }
}
