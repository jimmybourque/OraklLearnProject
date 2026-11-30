namespace JbtiEvolution.OraklLearn.Types.Models
{
    public enum RegistryRelationship
    {
        Unknown = 0,
        PublishingToCatalog = 1,
        LinkingToCatalog = 2
    }

    public enum LinkingMode
    {
        Unknown = 0,
        Publishing = 1,
        Linking = 2
    }

    public enum OperationType
    {
        Unknown = 0,
        Apply = 1,
        Remove = 2
    }

    public enum InteractionScope
    {
        Unknown = 0,
        User = 1,
        Integrity = 2
    }
}
