using JbtiEvolution.OraklLearn.Types.Messaging;
using System.Text.Json.Serialization;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public sealed class IndexingCommandMessage : StructureMessage
    {
        public const string SCHEMA = "INDEXING-COMMAND";
        public const uint VERSION = 1;

        [Obsolete("Only used by the serializer", true)]
        public IndexingCommandMessage() { }

        public IndexingCommandMessage(Guid orderId, IndexingCommandContent content, IndexationAction action)
        {
            if (orderId == Guid.Empty)
                throw new ArgumentNullException(nameof(orderId));

            _ = content ?? throw new ArgumentNullException(nameof(content));

            if (action == IndexationAction.Unknown)
                throw new ArgumentNullException(nameof(action));


            Schema = SCHEMA;
            Version = VERSION;

            TransactionId = orderId;
            Created = DateTime.Now;
            Content = content;
            Action = action;

            Validate();
        }

        /// <summary>
        /// Information associated with the content referenced by the order
        /// </summary>
        [JsonPropertyName("content")]
        public IndexingCommandContent Content { get; set; }

        /// <summary>
        /// Requested index action, such as add or remove.
        /// </summary>
        [JsonPropertyName("action")]
        public IndexationAction Action { get; set; }


        public void Validate()
        {
            if (TransactionId == Guid.Empty)
                throw new ArgumentException($"'{nameof(TransactionId)}' can not be {TransactionId}");

            _ = Content ?? throw new ArgumentNullException(nameof(Content));

            if (Action == IndexationAction.Unknown)
                throw new ArgumentException($"Unknown value '{nameof(IndexationAction)}.{Action}'");

            Content.Validate();
        }
    }
}
