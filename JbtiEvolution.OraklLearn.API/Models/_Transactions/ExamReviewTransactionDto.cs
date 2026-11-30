using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ExamReviewTransactionDto : TransactionDto
    {
        public ExamReviewTransactionDto() { }

        public ExamReviewTransactionDto(ExamReviewTransaction data)
            : base(data)
        {
            // Clone
            Questions = data.Questions == null ? null : JsonTool.Clone(data.Questions);
        }

        [JsonPropertyOrder(1)]
        [JsonPropertyName("questions")]
        public List<ExamQuestion>? Questions { get; set; } = [];


        /// <summary>
        /// Example used by Swagger
        /// </summary>
        internal override void FillExample()
        {
            base.FillExample();

        }
    }
}
