using JbtiEvolution.OraklLearn.Types.Models;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public class ExamReviewTransaction : TransactionBase
    {
        public const string SCHEMA = "EXAM-REVIEW-REQUEST-V1";

        public ExamReviewTransaction()
        {
            Schema = SCHEMA;
            Version = 1;
        }

        [JsonPropertyOrder(20)]
        [JsonPropertyName("language")]
        public string Language { get; set; }

        [JsonPropertyOrder(21)]
        [JsonPropertyName("questions")]
        public List<ExamQuestion> Questions { get; set; } = [];

        protected override string GetContextLanguage() => Language;

        public override string GetLabel() => TransactionMessages.ExamReviewLabel;
    }
}
