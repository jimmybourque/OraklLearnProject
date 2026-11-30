using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    public interface IQuestionValidable
    {
        ExamQuestionSchema Schema { get; }
        List<ValidationError> Errors { get; }
        bool Validate(ExamQuestion question);
    }
}
