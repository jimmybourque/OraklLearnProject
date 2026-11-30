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

            // Statement with an error
            Affirmation = "The sky is yellow",

            // Multiple choices list
            Answers = [
                {
                    Text = "blue", // Correct word
                    Reference = "yellow", // Incorrect word
                    Phrase = "The sky is blue",
                    IsValid = true,
                    Index = 1
                },
                {
                    Text = "space",
                    Reference = "sky",
                    Phrase = "The space is yellow",
                    IsValid = false,
                    Index = 1
                },
                {
                    ... // More invalid answers
                }
            ]
        }             
    */

    public class FindErrorQuestionValidator : QuestionValidatorBase
    {
        public FindErrorQuestionValidator() : base(ExamQuestionTypes.FindError)
        {
            Schema.Affirmation = new()
            {
                Label = QuestionValidation.Statement,
                Minimum = 30,
                MinimumWarning = 60,
                Maximum = 500,
                MaximumWarning = 350
            };

            Schema.Answers = new()
            {
                Range = new()
                {
                    Label = QuestionValidation.Word,
                    Minimum = 4,
                    Maximum = 5
                },
                Text = new()
                {
                    Label = QuestionValidation.GoodWord,
                    Minimum = 3,
                    Maximum = 40,
                    MaximumWarning = 30
                },
                Reference = new()
                {
                    Label = QuestionValidation.BadWord,
                    Minimum = 3,
                    Maximum = 40,
                    MaximumWarning = 30
                },
                IsValid = new()
                {
                    Label = QuestionValidation.Word,
                    Valid = new IntegerRange(1, 1)
                },
                Phrase = new()
                {
                    Label = QuestionValidation.CorrectedStatement,
                    Minimum = 70,
                    Maximum = 750
                }
            };
        }

        protected override void ValidateCustom(ExamQuestion question)
        {
            question.Answers?.ForEach(a =>
            {
                // Ensure that the incorrect affirmation contains the incorrect word to be replaced.
                if (question.Affirmation != null && a.Reference != null)
                    if (!question.Affirmation.Contains(a.Reference))
                        AddFatal(question, QuestionValidation.FindError_IncorrectWord);

                // Ensure that the correct sentence contains the correct word.
                if (a.Phrase != null && a.Text != null)
                    if (!a.Phrase.Contains(a.Text))
                        AddFatal(question, QuestionValidation.FindError_CorrectWord);

                // The incorrect word (reference) must be different from the replacement word (text)
                if (a.Reference == a.Text)
                    AddFatal(question, QuestionValidation.FindError_WordConflict);
            });


            // The incorrect statement must not appear in the possible corrections
            if (question.Answers?
                .Any(a => a.Phrase?.ToLower()
                    .Equals(question.Affirmation?.ToLower()) == true) == true)
                AddFatal(question, QuestionValidation.FindError_StatementConflict);
        }
    }
}
