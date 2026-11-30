namespace JbtiEvolution.OraklLearn.Indexer.Configuration;

/// <summary>
/// Defines the Azure Service Bus queue consumed by the worker.
/// </summary>
public sealed class ServiceBusSettings
{
    /// <summary>
    /// Connection string used to connect to the Service Bus namespace and queue.
    /// </summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// Name of the Azure Service Bus queue containing index order events.
    /// </summary>
    public string QueueName { get; set; } = string.Empty;

    /// <summary>
    /// Maximum time, in minutes, that a message may wait for the data-integrity mutex.
    /// </summary>
    public int DataIntegrityAllowedMinutes { get; set; } = 5;
}
