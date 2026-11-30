using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Messaging
{
    public class StructureMessage
    {
        [JsonPropertyName("schema")]
        public string Schema { get; set; }

        [JsonPropertyName("version")]
        public uint Version { get; set; }

        [JsonPropertyName("transactionId")]
        public Guid TransactionId { get; set; }

        [JsonPropertyName("created")]
        public DateTime Created { get; set; }

        [JsonPropertyName("hashDat")]
        public string HashDat { get; set; }

        [JsonPropertyName("hashAlg")]
        public string HashAlg { get; set; }
    }
}
