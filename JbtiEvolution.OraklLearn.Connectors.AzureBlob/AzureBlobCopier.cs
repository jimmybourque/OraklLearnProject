using Azure;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob.Models;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Diagnostics;

namespace JbtiEvolution.OraklLearn.Connectors.AzureBlob
{
    public class AzureBlobCopier
    {
        private const int MIN_PARALLELISM = 1;
        private const int MIN_SAS_DURATION_MINUTES = 1;

        private readonly ITracable _tracer;
        private readonly ContainerStorageSettings _sourceSettings;
        private readonly ContainerStorageSettings _destinationSettings;
        private readonly int _parallelism;
        private readonly int _sasDurationMinutes;


        /// <param name="parallelism">Maximum threads that copy contents</param>
        /// <param name="sasDurationMinutes">The maximum time to copy all contents</param>
        public AzureBlobCopier(
            ContainerStorageSettings sourceSettings, ContainerStorageSettings destinationSettings,
            int parallelism, int sasDurationMinutes, ITracable tracer)
        {
            _sourceSettings = sourceSettings ?? throw new ArgumentNullException(nameof(sourceSettings));
            _destinationSettings = destinationSettings ?? throw new ArgumentNullException(nameof(destinationSettings));

            _parallelism = parallelism >= MIN_PARALLELISM ? parallelism
                : throw new ArgumentException($"Parallelism must be at least {MIN_PARALLELISM} (received: {parallelism}).");

            _sasDurationMinutes = sasDurationMinutes >= MIN_SAS_DURATION_MINUTES ? sasDurationMinutes
                : throw new ArgumentException($"Blob SAS duration must be at least {MIN_SAS_DURATION_MINUTES} (received: {sasDurationMinutes}).");

            _tracer = tracer ?? throw new ArgumentNullException(nameof(tracer));
        }

        public async Task<bool> ServerSideCopyAsync(CopierBlobItem[] blobs, CancellationToken cancellationToken = default)
        {
            try
            {
                // Source: Build a single container-level SAS for the source (reuse for all blobs)
                var now = DateTimeOffset.UtcNow;
                var sasExpiry = TimeSpan.FromMinutes(_sasDurationMinutes);
                var srcSharedKey = new StorageSharedKeyCredential(_sourceSettings.AccountName, _sourceSettings.AccessKey);

                var srcSasBuilder = new BlobSasBuilder
                {
                    BlobContainerName = _sourceSettings.ContainerName,
                    Resource = "c", // Container level
                    StartsOn = now.AddMinutes(-5),
                    ExpiresOn = now.Add(sasExpiry)
                };

                srcSasBuilder.SetPermissions(BlobContainerSasPermissions.Read);
                string srcSasQuery = $"?{srcSasBuilder.ToSasQueryParameters(srcSharedKey)}";
                string srcContainerBaseUrl = $"https://{_sourceSettings.AccountName}.blob.core.windows.net/{_sourceSettings.ContainerName}/";


                // Destination: Prepare the client
                string dstEndpoint = $"https://{_destinationSettings.AccountName}.blob.core.windows.net";
                var dstCredential = new StorageSharedKeyCredential(_destinationSettings.AccountName, _destinationSettings.AccessKey);
                var dstContainerUri = new Uri($"{dstEndpoint}/{_destinationSettings.ContainerName}");
                var dstContainer = new BlobContainerClient(dstContainerUri, dstCredential);


                var parallelOptions = new ParallelOptions
                {
                    MaxDegreeOfParallelism = Math.Max(1, _parallelism),
                    CancellationToken = cancellationToken
                };

                await AsyncCopy(srcContainerBaseUrl, srcSasQuery, dstContainer, blobs, parallelOptions);

                if (_tracer.HasError)
                    _tracer.TraceEvent(Severity.Information,
                        AzBlobCodes.ServerSideCopySucceeded, AzBlobMessages.ServerSideCopySucceeded);

                return !_tracer.HasError;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                throw;
            }
        }


        private async Task AsyncCopy(string sourceUrl, string sourceSasQuery,
            BlobContainerClient destinationContainer,
            CopierBlobItem[] blobs, ParallelOptions parallelOptions)
        {
            await Parallel.ForEachAsync(blobs, parallelOptions, async (blob, ct) =>
            {
                try
                {
                    var srcSas = new Uri($"{sourceUrl}{Uri.EscapeDataString(blob.SourceId)}{sourceSasQuery}");
                    var dstBlobClient = destinationContainer.GetBlobClient(blob.DestinationId);


                    // Start a server-side copy
                    var options = new BlobCopyFromUriOptions() { AccessTier = AccessTier.Hot };
                    CopyFromUriOperation startResp = await dstBlobClient.StartCopyFromUriAsync(srcSas, options, cancellationToken: ct);


                    // Poll until completion
                    DateTimeOffset deadline = DateTimeOffset.UtcNow.AddMinutes(_sasDurationMinutes);
                    BlobProperties props;

                    do
                    {
                        if (DateTimeOffset.UtcNow >= deadline)
                            throw new TimeoutException($"Copy did not complete for {blob.SourceId}.");

                        TimeSpan remaining = deadline - DateTimeOffset.UtcNow;
                        TimeSpan delay = remaining < TimeSpan.FromSeconds(3) ? remaining : TimeSpan.FromSeconds(3);

                        await Task.Delay(delay, ct);

                        props = await dstBlobClient.GetPropertiesAsync(cancellationToken: ct);
                    }
                    while (props.CopyStatus == CopyStatus.Pending);


                    if (props.CopyStatus != CopyStatus.Success)
                        TraceError(AzBlobCodes.ServerSideCopyFailed,
                            blob, props.CopyStatus.ToString(), props.CopyStatusDescription, props.CopyId);

                }
                catch (RequestFailedException ex)
                {
                    Debug.Assert(false, "You should investigate why the copy has failed");
                    TraceError(AzBlobCodes.ServerSideCopyException1, blob, typeof(RequestFailedException).Name, ex.Message);
                }
                catch (OperationCanceledException ex)
                {
                    TraceError(AzBlobCodes.ServerSideCopyException2, blob, typeof(OperationCanceledException).Name, ex.Message);
                }
                catch (Exception ex)
                {
                    TraceError(AzBlobCodes.ServerSideCopyException3, blob, ex.GetType().Name, ex.Message);
                }
            });
        }


        private void TraceError(int code, CopierBlobItem item, string state, string message, string? copyId = null)
        {
            string error = $"Server-side blob copy: {message} (Code={state}, CopyId={copyId}, Src={item.SourceId}, Dst={item.DestinationId})";

            _tracer.TraceEvent(Severity.Error, code, error);
        }
    }
}
