namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class BookLogEntry
    {
        public DateTime DateTime { get; set; }
        public required LogEntry Log { get; set; }
    }
}
