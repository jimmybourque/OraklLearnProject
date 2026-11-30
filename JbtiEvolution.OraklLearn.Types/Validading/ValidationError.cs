using System.Diagnostics;

namespace JbtiEvolution.OraklLearn.Types.Validading
{
    [DebuggerDisplay("{Message} [fatal={IsFatal}]")]
    public class ValidationError
    {
        public int? QuestionIndex { get; set; }
        public int? AnswerIndex { get; set; }
        public required string Message { get; set; }
        public bool IsFatal { get; set; }
    }
}
