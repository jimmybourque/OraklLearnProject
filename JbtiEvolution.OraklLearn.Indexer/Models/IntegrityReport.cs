using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Indexer.Models
{
    internal sealed class IntegrityReport
    {
        [JsonPropertyOrder(0)]
        public DateTime GeneratedAtUtc { get; set; }

        [JsonPropertyOrder(1)]
        public List<IntegrityReportEntry<Guid>> InconsistentBooks { get; set; } = [];

        [JsonPropertyOrder(2)]
        public List<IntegrityReportEntry<Guid>> ChildlessIndexedBooks { get; set; } = [];

        [JsonPropertyOrder(3)]
        public List<IntegrityReportEntry<Guid>> ChildlessIndexedExams { get; set; } = [];

        [JsonPropertyOrder(4)]
        public List<IntegrityReportEntry<string>> InconsistentProfiles { get; set; } = [];

        [JsonPropertyOrder(5)]
        public List<IntegrityReportEntry<Guid>> OrphanedBooks { get; set; } = [];

        [JsonPropertyOrder(6)]
        public List<IntegrityReportEntry<Guid>> OwnershipRevocations { get; set; } = [];

        [JsonPropertyOrder(7)]
        public List<IntegrityReportEntry<Guid>> Sanitization { get; set; } = [];

        [JsonPropertyOrder(8)]
        public LogTracer Tracer { get; set; } = new();

        public bool HasDetectedIssue()
        {
            return InconsistentBooks.Count > 0 || ChildlessIndexedBooks.Count > 0 || ChildlessIndexedExams.Count > 0
                || InconsistentProfiles.Count > 0 || OrphanedBooks.Count > 0 || OwnershipRevocations.Count > 0
                || Sanitization.Count > 0 || Tracer.HasError;
        }

        public void Started(int code, string message)
        {
            string text = $"[{IndexerMessages.Step_Started}] {DateTime.Now:yyyy-MM-dd HH-mm} - {message}";

            Tracer.TraceEvent(Severity.Information, code, text);
            Console.WriteLine(text);
        }

        public void Stopped(int code, string message)
        {
            string text = $"[{IndexerMessages.Step_Stopped}] {DateTime.Now:yyyy-MM-dd HH-mm} - {message}";

            Tracer.TraceEvent(Severity.Information, code, text);
            Console.WriteLine(text);
        }
    }
}
