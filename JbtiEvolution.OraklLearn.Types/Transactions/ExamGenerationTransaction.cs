using JbtiEvolution.OraklLearn.Types.Models;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class ExamGenerationTransaction : TransactionBase
    {
        public const string SCHEMA = "EXAM-GENERATOR-REQUEST-V1";

        public ExamGenerationTransaction()
        {
            Schema = SCHEMA;
            Version = 1;
        }

        [JsonPropertyOrder(20)]
        [JsonPropertyName("settings")]
        public ExamSettings? Settings { get; set; }

        [JsonPropertyOrder(21)]
        [JsonPropertyName("exam")]
        public Exam? Exam {  get; set; }

        [JsonPropertyOrder(22)]
        [JsonPropertyName("bookTitle")]
        public string? BookTitle { get; set; }

        protected override string GetContextLanguage() => Settings?.Language;

        public override string GetLabel() => TransactionMessages.ExamGeneratorLabel;
    }
}
