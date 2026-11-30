using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    public static class ValidatorFactory
    {
        public static ExamQuestionSchema[] GetSchemas()
        {
            List<ExamQuestionSchema> schemas = [];

            foreach (ExamQuestionTypes kind in Enum.GetValues(typeof(ExamQuestionTypes)))
            {
                if (kind != ExamQuestionTypes.Undefined)
                    schemas.Add(GetInstance(kind).Schema);
            }

            return [.. schemas];
        }

        public static IQuestionValidable GetInstance(ExamQuestionTypes type) => type switch
        {
            ExamQuestionTypes.LineLink => new LineLinkQuestionValidator(),
            ExamQuestionTypes.Choices => new ChoicesQuestionValidator(),
            ExamQuestionTypes.YesNo => new YesNoQuestionValidator(),
            ExamQuestionTypes.Text => new TextQuestionValidator(),
            ExamQuestionTypes.Select => new SelectQuestionValidator(),
            ExamQuestionTypes.WordBox => new WordboxQuestionValidator(),
            ExamQuestionTypes.FindError => new FindErrorQuestionValidator(),
            ExamQuestionTypes.MatrixCategory => new MatrixCategoryQuestionValidator(),
            ExamQuestionTypes.Flow => new FlowQuestionValidator(),
            ExamQuestionTypes.Scrambled => new ScrambledQuestionValidator(),
            ExamQuestionTypes.Intruder => new IntruderQuestionValidator(),
            ExamQuestionTypes.Undefined => null,
            _ => null,
        };
    }
}
