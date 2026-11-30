namespace JbtiEvolution.OraklLearn.AdminAPI.Models;

/// <summary>
/// Connection details for the Indexer queue used to remove catalog 
/// and profile links.
/// </summary>
public sealed class IndexerQueueSettings
{
    public string QueueName { get; set; } = string.Empty;
    public string ConnectionString { get; set; } = string.Empty;
}
