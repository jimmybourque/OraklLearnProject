using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    /*      
         Properties usage definition

         {
             QuestionKind = "matrixcategory",

             // Question and answer explanation
             QuestionText = "Text of the question",
             Explanation = "Explanation of each word's relationship with each category",

             // Available categories
             References = [ "category1", "category2", etc.]

             // Subject list
             Answers = [
                 {
                     // Name of the subject
                     Text = "Subject 1",

                     // Related categories to the subject
                     References = [ "category1", etc.]

                     Index = 1
                 },
                 {
                     ...
                     Index = 2
                 }
             ]
         }             
     */

    internal class MatrixCategoryQuestionValidator : QuestionValidatorBase
    {
        public MatrixCategoryQuestionValidator() : base(ExamQuestionTypes.MatrixCategory)
        {
            Schema.References = new()
            {
                Range = new()
                {
                    Label = QuestionValidation.Category,
                    Minimum = 2,
                    Maximum = 3
                },
                Text = new()
                {
                    Label = QuestionValidation.Category,
                    Minimum = 2,
                    MinimumWarning = 5,
                    Maximum = 40
                }
            };

            Schema.Answers = new()
            {
                Range = new()
                {
                    Label = QuestionValidation.Subject,
                    Minimum = 2,
                    Maximum = 5
                },
                Text = new()
                {
                    Label = QuestionValidation.Subject,
                    Minimum = 1,
                    MinimumWarning = 5,
                    Maximum = 40
                },
                References = new()
                {
                    Range = new()
                    {
                        Label = $"{QuestionValidation.Subject}-{QuestionValidation.Category}",
                        Minimum = 1,
                        Maximum = 3
                    },
                    Text = new()
                    {
                        Label = $"{QuestionValidation.Subject}-{QuestionValidation.Category}",
                        Minimum = 2,
                        Maximum = 40
                    }
                }
            };
        }

        protected override void ValidateCustom(ExamQuestion question)
        {
            // Each answer (subject) must not use the same word used by a category
            if (question.Answers != null &&
                question.Answers.All(ans => question.References!.ToList().All(r => r == ans.Text)))
                AddFatal(question, QuestionValidation.MatrixCategory_SubjectAndCategoryConflict1);


            // Each answer must refer to references that exist as choices.
            //
            // - [Root] -> References
            //   Contains the categories offered as choices
            // - [Root] -> Answers -> References
            //   Contains the name of the categories to which the answer belongs.
            if (question.Answers != null && question.References != null)
                foreach (var answer in question.Answers)
                {
                    if (answer.References != null)
                        foreach (var reference in answer.References!)
                            if (!question.References.Any(r => r == reference))
                            {
                                AddFatal(question, answer, QuestionValidation.MatrixCategory_SubjectAndCategoryConflict1);
                                break;
                            }
                }
        }
    }
}
