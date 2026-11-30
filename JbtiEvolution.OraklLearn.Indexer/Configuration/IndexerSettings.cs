namespace JbtiEvolution.OraklLearn.Indexer.Configuration;

/// <summary>
/// Defines all Blob Storage locations and concurrency settings used by the indexer.
/// </summary>
public sealed class IndexerSettings
{
    /// <summary>
    /// Blob name of the searchable book index JSON document.
    /// </summary>
    public string BookIndexBlobName { get; set; } = string.Empty;

    /// <summary>
    /// Blob name of the searchable exam index JSON document.
    /// </summary>
    public string ExamIndexBlobName { get; set; } = string.Empty;

    /// <summary>
    /// Blob name of the user-and-content registry index JSON document.
    /// </summary>
    public string RegistryIndexBlobName { get; set; } = string.Empty;
}
