using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class ExamGenerationTransactionDto : TransactionDto
    {
        public ExamGenerationTransactionDto() { }

        public ExamGenerationTransactionDto(ExamGenerationTransaction data)
            : base(data)
        {
            BookTitle = data.BookTitle;

            // Clone
            Exam = data.Exam == null ? null : JsonTool.Clone(data.Exam);
        }

        [JsonPropertyOrder(1)]
        [JsonPropertyName("exam")]
        public Exam? Exam { get; set; }

        [JsonPropertyOrder(2)]
        [JsonPropertyName("bookTitle")]
        public string? BookTitle { get; set; }


        /// <summary>
        /// Example used by Swagger
        /// </summary>
        internal override void FillExample()
        {
            base.FillExample();
            Exam = ExamExample.GenerateExample();
            BookTitle = "Building a plan at home";
        }
    }
}
