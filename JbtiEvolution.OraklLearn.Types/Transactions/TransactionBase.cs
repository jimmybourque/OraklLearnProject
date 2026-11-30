using JbtiEvolution.OraklLearn.Types.Models;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Transactions
{
    public abstract class TransactionBase
    {
        [JsonPropertyOrder(0)]
        [JsonPropertyName("schema")]
        public string Schema { get; set; }

        [JsonPropertyName("version")]
        [JsonPropertyOrder(1)]
        public uint Version { get; set; }

        [JsonPropertyOrder(2)]
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [JsonPropertyOrder(3)]
        [JsonPropertyName("state")]
        public States State { get; set; }

        [JsonPropertyOrder(4)]
        [JsonPropertyName("created")]
        public string? Created { get; set; }

        [JsonPropertyOrder(5)]
        [JsonPropertyName("started")]
        public string? Started { get; set; }

        [JsonPropertyOrder(6)]
        [JsonPropertyName("updated")]
        public string? Updated { get; set; }

        [JsonPropertyOrder(7)]
        [JsonPropertyName("logs")]
        public string[]? Logs { get; set; }

        [JsonPropertyOrder(8)]
        [JsonPropertyName("userId")]
        public string UserId { get; set; }

        [JsonPropertyOrder(9)]
        [JsonPropertyName("tenantId")]
        public Guid TenantId { get; set; }

        [JsonPropertyOrder(10)]
        [JsonPropertyName("objectId")]
        public Guid ObjectId { get; set; }


        /// <summary>
        /// Used by the current culture of the processing thread.
        /// </summary>
        public string GetContextCulture()
        {
            return GetContextLanguage() ?? "en";
        }

        protected abstract string GetContextLanguage();

        public abstract string GetLabel();
    }
}
