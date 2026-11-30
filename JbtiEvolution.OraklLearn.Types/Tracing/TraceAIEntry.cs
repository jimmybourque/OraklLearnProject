using JbtiEvolution.OraklLearn.Types.Models;

namespace JbtiEvolution.OraklLearn.Types.Tracing
{
    public class TraceAIEntry
    {
        public DateTime DateTime { get; set; }
        public Severity Severity { get; set; }
        public string? Request { get; set; }
        public string? RawResponse { get; set; }
        public string? PrettyResponse { get; set; }
    }
}
