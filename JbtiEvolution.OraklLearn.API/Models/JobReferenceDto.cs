using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class JobReferenceDto
    {
        [JsonPropertyName("transactionId")]
        public Guid TransactionId { get; set; }
    }
}
