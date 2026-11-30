using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Indexer.Models
{
    internal sealed class IntegrityReportEntry<T>
    {
        public class LogEntry()
        {
            public Severity Severity { get; set; }
            public string Message { get; set; }
        }

        public required T ID { get; set; }
        public List<LogEntry> Logs { get; set; } = [];

        public void Error(string message) => Logs.Add(new LogEntry()
        {
            Severity = Severity.Error,
            Message = message
        });

        public void Information(string message) => Logs.Add(new LogEntry()
        {
            Severity = Severity.Information,
            Message = message
        });
    }
}
