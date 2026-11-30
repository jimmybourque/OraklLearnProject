using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Tracing
{
    public interface ITracable
    {
        public bool HasError { get; }

        public void TraceEvent(Severity severity, int code, string text, string? taskId = null);
        public void TraceBook(Book book);
    }
}
