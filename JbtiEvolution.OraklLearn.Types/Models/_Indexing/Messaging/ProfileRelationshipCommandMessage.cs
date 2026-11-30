using JbtiEvolution.OraklLearn.Types.Messaging;

namespace JbtiEvolution.OraklLearn.Types.Models
{
    public sealed class ProfileRelationshipCommandMessage : StructureMessage
    {
        public const string SCHEMA = "LINK-PROFILE";
        public const uint VERSION = 1;

        public Guid ContentId { get; set; }

        public string ProfileId { get; set; }

        public IndexingContentKind ContentKind { get; set; }

        public LinkingMode Mode { get; set; }

        public OperationType Operation { get; set; }

        public InteractionScope Scope { get; set; }


        [Obsolete("Only used by the serializer", true)]
        public ProfileRelationshipCommandMessage() { }

        public ProfileRelationshipCommandMessage(Guid orderId, IndexingContentKind contentKind,
            Guid contentId, string profileId, LinkingMode mode, OperationType operation, InteractionScope scope)
        {
            if (orderId == Guid.Empty) throw new ArgumentNullException(nameof(orderId));
            if (contentId == Guid.Empty) throw new ArgumentNullException(nameof(contentId));
            if (string.IsNullOrWhiteSpace(profileId)) throw new ArgumentNullException(nameof(profileId));
            if (contentKind == IndexingContentKind.Unknown) throw new ArgumentNullException(nameof(contentKind));
            if (mode == LinkingMode.Unknown) throw new ArgumentNullException(nameof(mode));
            if (operation == OperationType.Unknown) throw new ArgumentNullException(nameof(operation));
            if (scope == InteractionScope.Unknown) throw new ArgumentNullException(nameof(scope));

            Schema = SCHEMA;
            Version = VERSION;

            TransactionId = orderId;
            Created = DateTime.Now;

            ContentId = contentId;
            ProfileId = profileId;
            ContentKind = contentKind;
            Mode = mode;
            Operation = operation;
            Scope = scope;
        }
    }
}