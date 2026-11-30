using JbtiEvolution.OraklLearn.Types.Transactions;
using Swashbuckle.AspNetCore.Annotations;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class FinetunePromptTransactionDto : TransactionDto
    {
        public FinetunePromptTransactionDto() { }

        public FinetunePromptTransactionDto(FinetunePromptTransaction data)
            : base(data)
        {
            Prompts = data.Prompts != null ? new List<string>(data.Prompts) : null;
        }


        [SwaggerSchema("The list of a few generated subjects from the given user information, from which the user will choose one.")]
        [JsonPropertyOrder(1)]
        [JsonPropertyName("prompts")]
        public List<string>? Prompts { get; set; }


        /// <summary>
        /// Example used by Swagger
        /// </summary>
        internal override void FillExample()
        {
            base.FillExample();

            Prompts = [
                "What are the most efficient components for designing a wind turbine?",
                "What are the safest materials for manufacturing a spacecraft?",
                "What are the most durable materials for constructing a bridge?"
            ];
        }
    }
}
