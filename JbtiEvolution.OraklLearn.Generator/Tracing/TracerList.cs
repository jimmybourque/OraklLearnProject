using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;

namespace JbtiEvolution.OraklLearn.Generator.Tracing
{
    public class TracerList : ITracable
    {
        public List<ITracable> Tracers { get; private set; } = [];

        public bool HasError { get { lock (this) return Tracers.FirstOrDefault()?.HasError == true; } }

        public void Add(ITracable tracer)
        {
            ArgumentNullException.ThrowIfNull(tracer);
            Tracers.Add(tracer);
        }

        public void TraceBook(Book book)
        {
            Tracers.ForEach(t => t.TraceBook(book));
        }

        public void TraceEvent(Severity severity, int code, string text, string? taskId = null)
        {
            Tracers.ForEach(t => t.TraceEvent(severity, code, text, taskId));
        }
    }
}
