namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class LogEntry
    {
        public object? Sender { get; set; }
        public int Code { get; set; }
        public string? Text { get; set; }
        public Severity Severity { get; set; }
        public string? TaskId { get; set; }

        public override string ToString()
        {
            return $"{Code} - {Severity} - {Text}";
        }
    }

    public enum Severity
    {
        Information = 0,
        Error = 1,
        Advisor = 2
    }
}
