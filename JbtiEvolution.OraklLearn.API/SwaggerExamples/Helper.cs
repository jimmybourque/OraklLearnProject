using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.API.SwaggerExamples
{
    public static class Helper
    {
        public static ExamScores CreateScore() => new()
        {
            Scrambled = 2,
            Choices = 2,
            FindError = 2,
            Flow = 4,
            Text = 5,
            Intruder = 2,
            YesNo = 1,
            LineLink = 3,
            MatrixCategory = 5,
            Select = 2,
            WordBox = 4
        };

        public static List<ExamQuestion> CreateQuestions() =>
        [
            new ExamQuestion()
            {
                QuestionText = "Go to namespace JbtiEvolution.OraklLearn.Types.Validading to read Question Schemas"
            }
        ];
    }
}
