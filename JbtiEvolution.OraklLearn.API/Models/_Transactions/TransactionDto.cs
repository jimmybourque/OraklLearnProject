using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Swashbuckle.AspNetCore.Annotations;
using System.Globalization;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.API.Models
{
    public class TransactionDto
    {
        public TransactionDto() { }

        public TransactionDto(TransactionBase data)
        {
            Id = data.Id;
            State = data.State;
            Created = data.Created;
            Started = data.Started;
            Updated = data.Updated;
            Logs = data.Logs;
            UserId = data.UserId;

            if (DateTime.TryParseExact(data.Created, "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime result))
            {
                ElapsedSeconds = (int)(DateTime.Now - result).TotalSeconds;
            }
        }

        [SwaggerSchema("The unique identifier of the transaction.")]
        [JsonPropertyOrder(0)]
        [JsonPropertyName("id")]
        public Guid Id { get; set; }

        [SwaggerSchema("Specify whether the transaction is pending, running, or has ended with or without an error.")]
        [JsonPropertyOrder(1)]
        [JsonPropertyName("state")]
        public States State { get; set; }

        [SwaggerSchema("Specify when the transaction was created.")]
        [JsonPropertyOrder(2)]
        [JsonPropertyName("created")]
        public string? Created { get; set; }

        [SwaggerSchema("Indicate when the transaction processing has begun.")]
        [JsonPropertyOrder(3)]
        [JsonPropertyName("started")]
        public string? Started { get; set; }

        [SwaggerSchema("Indicate the last time the processing service updated the transaction information. You can use this value as a heartbeat signal.")]
        [JsonPropertyOrder(4)]
        [JsonPropertyName("updated")]
        public string? Updated { get; set; }

        [SwaggerSchema("Elapsed seconds since the transaction creation.")]
        [JsonPropertyOrder(4)]
        [JsonPropertyName("elapsedSeconds")]
        public int ElapsedSeconds { get; set; }

        [SwaggerSchema("The logs related to transaction processing.")]
        [JsonPropertyOrder(5)]
        [JsonPropertyName("logs")]
        public string[]? Logs { get; set; }

        [SwaggerSchema("The user ID that owns the exam should be in email format.")]
        [JsonPropertyOrder(6)]
        [JsonPropertyName("userId")]
        public string UserId { get; set; }

        internal virtual void FillExample()
        {
            Created = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            Id = Guid.NewGuid();
            Logs = ["The log will be retired soon"];
            Started = DateTime.Now.AddSeconds(-23).ToString("yyyyMMdd-HHmmss");
            Updated = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            State = States.Completed;
            UserId = "user@domain.com";
            ElapsedSeconds = 23;
        }
    }
}
