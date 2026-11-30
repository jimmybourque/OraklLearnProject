using JbtiEvolution.OraklLearn.Indexer.Services;

namespace JbtiEvolution.OraklLearn.Indexer.Workers;

/// <summary>
/// Hosted background service that starts and stops the queue listener with the application lifetime.
/// </summary>
public sealed class IndexerWorker(QueueListenerService queueListener, 
    IndexingCommandProcessor processor) : BackgroundService
{
    /// <summary>
    /// Starts queue processing and keeps the worker alive until shutdown is requested.
    /// </summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        Console.WriteLine("[WORKER] Initializing index files");
        await processor.CreateIndexesIfNotExist();


        Console.WriteLine("[WORKER] Indexer worker starting");

        await queueListener.StartAsync(stoppingToken);

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    /// <summary>
    /// Stops queue processing before the host completes shutdown.
    /// </summary>
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("[WORKER] Indexer worker stopping");

        await queueListener.StopAsync(cancellationToken);
        await base.StopAsync(cancellationToken);
    }
}
