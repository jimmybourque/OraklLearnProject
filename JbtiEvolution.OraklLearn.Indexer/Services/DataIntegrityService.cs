using JbtiEvolution.OraklLearn.Core.Scheduling;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using Microsoft.Extensions.Options;

namespace JbtiEvolution.OraklLearn.Indexer.Services;

/// <summary>
/// Perform a full integrity check of the index files and the catalog storage. 
/// It is intended to be run periodically to ensure that the index files are consistent 
/// with the catalog storage.
/// </summary>
public sealed class DataIntegrityService(
    CatalogStorageService catalogService,
    ProfileStorageService profileService,
    IndexerStorageService indexerService,
    IOptions<IndexerSettings> indexerSettings,
    StorageMutex mutex) : IScheduledJobRunner
{
    public async Task RunAsync(string scheduleName, CancellationToken cancellationToken)
    {
        // Since all instances are locked, perform the data integrity check
        var processor = new DataIntegrityProcessor(catalogService, profileService, indexerService, mutex, indexerSettings);
        await processor.Run(cancellationToken);
    }
}