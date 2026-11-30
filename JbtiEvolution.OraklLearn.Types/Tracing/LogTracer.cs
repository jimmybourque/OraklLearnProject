using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Tracing
{
    public class LogTracer() : ITracable
    {
        public List<LogEntry> Logs { get; private set; } = [];

        public bool HasError { get { lock (Logs) return Logs.Any(l => l.Severity == Severity.Error); } }

        public void TraceEvent(Severity severity, int code, string text, string? taskId = null)
        {
            lock (Logs)
            {
                // A second LogEntry is created because this object must be immutable throughout the entire source code.
                // This prevents the object from being modified outside of this tracer.
                Logs.Add(new LogEntry() { Code = code, Text = text, Severity = severity, TaskId = taskId });
            }
        }

        public void TraceBook(Book book)
        {
            // Ignore this method
        }

        public void TraceAI(Severity severity, string request, string rawResponse, string? prettyReponse)
        {
            // Ignore this method
        }
    }
}