using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Tracing;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class BookHistory
    {
        public DateTime StartedTime { get; set; }
        public DateTime EndedTime { get; set; }

        public required SystemSettings SystemSettings { get; set; }
        public required BookSettings BookSettings { get; set; }

        public required List<BookLogEntry> Logs { get; set; }
        public required List<BookEntry>? Books { get; set; }
        public List<TraceAIEntry>? TraceAI { get; set; }
    }
}
