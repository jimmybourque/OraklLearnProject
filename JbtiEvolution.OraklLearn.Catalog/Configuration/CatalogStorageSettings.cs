namespace JbtiEvolution.OraklLearn.Catalog.Configuration;

/// <summary>
/// Defines the Azure Storage account used by the indexer.
/// </summary>
public sealed class CatalogStorageSettings
{
    /// <summary>
    /// Azure Storage account name.
    /// </summary>
    public string AccountName { get; set; } = string.Empty;

    /// <summary>
    /// Azure Storage shared key used to access Blob Storage.
    /// </summary>
    public string AccountKey { get; set; } = string.Empty;

    /// <summary>
    /// Fallback container used when a more specific container setting is empty.
    /// </summary>
    public string CatalogContainer { get; set; } = string.Empty;
}
