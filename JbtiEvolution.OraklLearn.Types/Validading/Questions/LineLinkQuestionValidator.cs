using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    /*      
         Properties usage definition

         {
             QuestionKind = "linelink",

             // Question and answer explanation
             QuestionText = "Text of the question",
             Explanation = "Explanation of all the line link answers",

             // Line link definitions
             Answers = [
                 {
                     Text = "Left word 1",
                     Reference = "Right word 1",
                     Index = 1,
                     Phrase = "Short explanation why both words are related"
                 },
                 {
                     ... more linked words
                     Index = 2
                 }
             ]
         }             
     */

    public class LineLinkQuestionValidator : QuestionValidatorBase
    {
        public LineLinkQuestionValidator() : base(ExamQuestionTypes.LineLink)
        {
            // The explanation is build with answers phrases
            Schema.Explanation = null;

            Schema.Answers = new()
            {
                Range = new()
                {
                    Label = QuestionValidation.Choice,
                    Minimum = 3,
                    Maximum = 6
                },
                Text = new()
                {
                    Label = QuestionValidation.LeftLabel,
                    Minimum = 1,
                    Maximum = 50
                },
                Reference = new()
                {
                    Label = QuestionValidation.RightLabel,
                    Minimum = 1,
                    Maximum = 50
                },
                Phrase = new()
                {
                    Label = QuestionValidation.Explanation,
                    Minimum = 30,
                    MinimumWarning = 60,
                    Maximum = 200,
                    MaximumWarning = 150
                }
            };
        }

        protected override void ValidateCustom(ExamQuestion question)
        {
            List<string?>? left = question.Answers?.Select(ans => ans.Text).ToList();
            List<string?>? right = question.Answers?.Select(ans => ans.Reference).ToList();

            if (left != null && right != null)
            {
                if (left.Any(l => right.Any(r => r == l)))
                    AddFatal(question, QuestionValidation.LineLink_LeftWordConflict);

                if (left.GroupBy(x => x).Any(g => g.Count() > 1) ||
                    right.GroupBy(x => x).Any(g => g.Count() > 1))
                    AddFatal(question, QuestionValidation.LineLink_LeftRightWordConflict);
            }
        }
    }
}
