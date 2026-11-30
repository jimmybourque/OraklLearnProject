namespace JbtiEvolution.OraklLearn.Types.Models
{
    public class ValidationMessage
    {
        public ValidationMessage() { }

        public ValidationMessage(int code, string message)
        {
            Code = code;
            Message = message;
        }

        public int Code { get; set; }
        public string? Message { get; set; }
    }
}
