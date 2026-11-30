using Azure;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Text;

namespace JbtiEvolution.OraklLearn.Connectors.AzureBlob
{
    public class AzBlobStorage : IStorage
    {
        private readonly BlobSettings _settings;
        public int ExpiryMinutes { get; set; } = 720; // 12 hours

        public AzBlobStorage(BlobSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            _settings = settings;
        }

        public void DeleteWithPrefix(ITracable tracer, string prefix, string? taskId = null)
        {
            try
            {
                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.DeletingPrefixedFromBlobStorage,
                   string.Format(AzBlobMessages.DeletingPrefixedFromBlobStorage, prefix), taskId);

                int deleted = BlobStorageHelper.DeleteWithPrefix(_settings, prefix).Result;

                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.DeletingPrefixedFromBlobStorageSuccess,
                    string.Format(AzBlobMessages.DeletingPrefixedFromBlobStorageSuccess, deleted, prefix), taskId);
            }
            catch (Exception ex)
            {
                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStoragePrefixedDeletionException, $"{prefix}\n{ex.Message}", taskId);

                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStoragePrefixedDeletionException,
                    string.Format(AzBlobMessages.AzureBlobStoragePrefixedDeletionException, prefix), taskId);
            }
        }

        public void Delete(ITracable tracer, string id, string? taskId = null)
        {
            try
            {
                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.DeletingFromBlobStorage, AzBlobMessages.DeletingFromBlobStorage, taskId);

                tracer.TraceEvent(Severity.Information, AzBlobCodes.DeletingFromBlobStorage, id, taskId);

                BlobStorageHelper.Delete(_settings, id);

                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.DeletingFromBlobStorageSuccess, AzBlobMessages.DeletingFromBlobStorageSuccess, taskId);
            }
            catch (Exception ex)
            {
                if (ex is AggregateException aggregate
                    && aggregate.InnerExceptions[0] is RequestFailedException exception
                    && exception.ErrorCode == "BlobNotFound")
                {
                    tracer.TraceEvent(Severity.Error,
                        AzBlobCodes.AzureBlobStorageBlobNotFound, $"ErrorCode={exception.ErrorCode}", taskId);
                }

                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStorageDeletionException, $"{id}\n{ex.Message}", taskId);

                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStorageDeletionException, AzBlobMessages.AzureBlobStorageDeletionException, taskId);
            }
        }

        public IStorageReference Write(ITracable tracer, string id, byte[] document,
            string fileExtension, string contentType, string? taskId = null, bool overwrite = false,
            string? contentLanguage = null, string? filename = null)
        {
            id = $"{id}.{fileExtension}";

            try
            {
                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.TransferringBytesToBlobStorage, AzBlobMessages.TransferringBytesToBlobStorage, taskId);

                tracer.TraceEvent(Severity.Information, AzBlobCodes.TransferringBytesToBlobStorage, id, taskId);

                IStorageReference reference = BlobStorageHelper.Write(_settings, id, document, contentType, overwrite, contentLanguage, filename);

                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.TransferringBytesToBlobStorageSuccess, AzBlobMessages.TransferringBytesToBlobStorageSuccess, taskId);

                return reference;
            }
            catch (Exception ex)
            {
                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStorageBytesWriteException, $"{id}\n{ex.Message}", taskId);

                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStorageBytesWriteException, AzBlobMessages.AzureBlobStorageBytesWriteException, taskId);

                return null;
            }
        }

        public IStorageReference WriteStream(ITracable tracer, string id, Stream stream,
            string fileExtension, string contentType, string? taskId = null, bool overwrite = false,
            string? contentLanguage = null, string? filename = null)
        {
            id = $"{id}.{fileExtension}";

            try
            {
                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.TransferringStreamToBlobStorage, AzBlobMessages.TransferringtStreamToBlobStorage, taskId);

                tracer.TraceEvent(Severity.Information, AzBlobCodes.TransferringStreamToBlobStorage, id, taskId);

                IStorageReference reference = BlobStorageHelper.WriteStream(_settings, stream, id, overwrite, contentType, contentLanguage, filename).Result;

                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.TransferringStreamToBlobStorageSuccess, AzBlobMessages.TransferringtStreamToBlobStorageSuccess, taskId);

                return reference;
            }
            catch (Exception ex)
            {
                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStorageStreamWriteException, $"{id}\n{ex.Message}", taskId);

                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStorageStreamWriteException, AzBlobMessages.AzureBlobStorageStreamWriteException, taskId);

                return null;
            }
        }

        public string ReadJson(ITracable tracer, string id, string? taskId = null)
        {
            int retry = 0;
            Exception? lastException = null;

            while (retry < 3)
            {
                try
                {
                    using Stream traceStm = ReadStream(tracer, id, taskId);

                    if (traceStm == null)
                        return null;

                    using MemoryStream memoryStream = new();

                    traceStm.CopyTo(memoryStream);
                    byte[] buffer = memoryStream.ToArray();

                    return Encoding.UTF8.GetString(buffer);
                }
                catch (Exception ex)
                {
                    retry++;
                    lastException = ex;

                    if (retry < 3)
                        Thread.Sleep(100);
                }
            }


            tracer.TraceEvent(Severity.Error,
                AzBlobCodes.ReadJsonException, $"{id}\n{lastException?.Message ?? "Unknown storage error"}", taskId);

            tracer.TraceEvent(Severity.Error,
                AzBlobCodes.ReadJsonException, AzBlobMessages.ReadJsonException, taskId);

            return null;
        }

        public async Task<string?> ReadJsonAsync(ITracable tracer, string id, CancellationToken cancellationToken, string? taskId = null)
        {
            int retry = 0;
            Exception? lastException = null;

            while (retry < 3)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    return await BlobStorageHelper.ReadTextAsync(
                        _settings,
                        id,
                        cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    retry++;

                    if (retry < 3)
                        await Task.Delay(100, cancellationToken);
                }
            }

            tracer.TraceEvent(Severity.Error, AzBlobCodes.ReadJsonException,
                $"{id}\n{lastException?.Message ?? "Unknown storage error"}", taskId);

            return null;
        }

        public bool? Exists(ITracable tracer, string id, string? taskId = null)
        {
            int retry = 0;
            Exception? _lastException = null;

            while (retry < 3)
                try
                {
                    tracer.TraceEvent(Severity.Information,
                        AzBlobCodes.IfBlobExists, AzBlobMessages.IfBlobExists, taskId);

                    tracer.TraceEvent(Severity.Information, AzBlobCodes.IfBlobExists, id, taskId);

                    bool result = BlobStorageHelper.Exists(_settings, id);

                    tracer.TraceEvent(Severity.Information, AzBlobCodes.IfBlobExistsSuccess,
                        string.Format(AzBlobMessages.IfBlobExistsSuccess, result), taskId);

                    return result;
                }
                catch (Exception ex)
                {
                    retry++;
                    _lastException = ex;
                }


            tracer.TraceEvent(Severity.Error,
                AzBlobCodes.IfBlobExistsException, $"{id}\n{_lastException!.Message}", taskId);

            tracer.TraceEvent(Severity.Error,
                AzBlobCodes.IfBlobExistsException, AzBlobMessages.IfBlobExistsException, taskId);

            return null;
        }

        public ETagJsonStorage? ReadJsonWithETag(ITracable tracer, string id, string? taskId = null)
        {
            int retry = 0;
            Exception? _lastException = null;

            while (retry < 3)
                try
                {
                    tracer.TraceEvent(Severity.Information,
                        AzBlobCodes.ReadJsonWithETag, AzBlobMessages.ReadJsonWithETag, taskId);

                    tracer.TraceEvent(Severity.Information, AzBlobCodes.ReadJsonWithETag, id, taskId);

                    BlobTextReadResult result = BlobStorageHelper.ReadTextWithETag(_settings, id);

                    if (result == null)
                        return null;

                    tracer.TraceEvent(Severity.Information,
                        AzBlobCodes.ReadJsonWithETagSuccess, AzBlobMessages.ReadJsonWithETagSuccess, taskId);

                    return new ETagJsonStorage(result.Text, result.ETag);
                }
                catch (Exception ex)
                {
                    retry++;
                    _lastException = ex;
                }


            tracer.TraceEvent(Severity.Error,
                AzBlobCodes.ReadJsonWithETagException, $"{id}\n{_lastException!.Message}", taskId);

            tracer.TraceEvent(Severity.Error,
                AzBlobCodes.ReadJsonWithETagException, AzBlobMessages.ReadJsonWithETagException, taskId);

            return null;
        }

        public string? ReadETag(ITracable tracer, string id, string? taskId = null)
        {
            int retry = 0;
            Exception? _lastException = null;

            while (retry < 3)
                try
                {
                    tracer.TraceEvent(Severity.Information,
                        AzBlobCodes.ReadETag, AzBlobMessages.ReadETag, taskId);

                    tracer.TraceEvent(Severity.Information, AzBlobCodes.ReadETag, id, taskId);

                    string? eTag = BlobStorageHelper.ReadETag(_settings, id);

                    if (eTag == null)
                        return null;

                    tracer.TraceEvent(Severity.Information,
                        AzBlobCodes.ReadETagSuccess, AzBlobMessages.ReadETagSuccess, taskId);

                    return eTag;
                }
                catch (Exception ex)
                {
                    retry++;
                    _lastException = ex;
                }


            tracer.TraceEvent(Severity.Error,
                AzBlobCodes.ReadETagException, $"{id}\n{_lastException!.Message}", taskId);

            tracer.TraceEvent(Severity.Error,
                AzBlobCodes.ReadETagException, AzBlobMessages.ReadETagException, taskId);

            return null;
        }

        public IStorageReference WriteJson(ITracable tracer, string id, string json, string? taskId = null, bool overwrite = false)
        {
            id = id.Replace(".json", "", StringComparison.OrdinalIgnoreCase);

            byte[] data = Encoding.UTF8.GetBytes(json);
            return Write(tracer, id, data, "json", "application/json", taskId, overwrite);
        }

        public bool SetMetadata(ITracable tracer, string id, IDictionary<string, string> metadata,
            string? ifMatch = null, string? taskId = null)
        {
            try
            {
                BlobStorageHelper.SetMetadata(_settings, id, metadata, ifMatch).GetAwaiter().GetResult();
                return true;
            }
            catch (Exception ex)
            {
                tracer.TraceEvent(Severity.Error, AzBlobCodes.AzureBlobStorageBytesWriteException,
                    $"{id}\n{ex.Message}", taskId);
                return false;
            }
        }

        public async Task<IStorageReference?> WriteJsonAsync(ITracable tracer, string id, string json, bool overwrite,
            CancellationToken cancellationToken, string? taskId = null)
        {
            id = id.Replace(".json", "", StringComparison.OrdinalIgnoreCase);

            try
            {
                return await BlobStorageHelper.WriteTextAsync(_settings, $"{id}.json", json, overwrite,
                    cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                tracer.TraceEvent(Severity.Error, AzBlobCodes.AzureBlobStorageBytesWriteException,
                    $"{id}.json\n{ex.Message}", taskId);
                return null;
            }
        }

        public ETagStorageReference? WriteJsonIfMatch(ITracable tracer, string id, string json, string ifMatchEtag, string? taskId = null)
        {
            id = id.Replace(".json", "", StringComparison.OrdinalIgnoreCase);

            byte[] data = Encoding.UTF8.GetBytes(json);
            return WriteIfMatch(tracer, id, data, "json", "application/json", ifMatchEtag, taskId);
        }

        private ETagStorageReference? WriteIfMatch(ITracable tracer, string id, byte[] document,
            string fileExtension, string contentType, string ifMatchEtag, string? taskId = null,
            string? contentLanguage = null, string? filename = null)
        {
            id = $"{id}.{fileExtension}";

            try
            {
                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.TransferringBytesEtagToBlobStorage, AzBlobMessages.TransferringBytesEtagToBlobStorage, taskId);

                tracer.TraceEvent(Severity.Information, AzBlobCodes.TransferringBytesEtagToBlobStorage, id, taskId);

                ETagStorageReference reference = BlobStorageHelper.WriteIfMatch(
                    _settings, id, document, contentType, ifMatchEtag, contentLanguage, filename);

                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.TransferringBytesEtagToBlobStorageSuccess, AzBlobMessages.TransferringBytesEtagToBlobStorageSuccess, taskId);

                return reference;
            }
            catch (RequestFailedException ex) when (ex.Status == 412) // HTTP 412 Precondition Failed 
            {
                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.TransferringBytesEtagPrecondFailed, $"{id}\n{ex.Message}", taskId);

                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.TransferringBytesEtagPrecondFailed, AzBlobMessages.TransferringBytesEtagPrecondFailed, taskId);

                return null;
            }
            catch (Exception ex)
            {
                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.TransferringBytesEtagWriteException, $"{id}\n{ex.Message}", taskId);

                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.TransferringBytesEtagWriteException, AzBlobMessages.TransferringBytesEtagWriteException, taskId);

                return null;
            }
        }

        public Stream ReadStream(ITracable tracer, string id, string? taskId = null)
        {
            try
            {
                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.AzureBlobStorageRead, AzBlobMessages.AzureBlobStorageRead, taskId);

                tracer.TraceEvent(Severity.Information, AzBlobCodes.AzureBlobStorageRead, id, taskId);

                Stream stream = BlobStorageHelper.ReadStream(_settings, id).Result;

                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.AzureBlobStorageReadSuccess, AzBlobMessages.AzureBlobStorageReadSuccess, taskId);

                return stream;
            }
            catch (Exception ex)
            {
                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStorageReadException, $"{id}\n{ex.Message}", taskId);

                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStorageReadException, AzBlobMessages.AzureBlobStorageReadException, taskId);

                return null;
            }
        }

        public string GetUrl(ITracable tracer, string id)
        {
            try
            {
                return BlobStorageHelper.GetUrl(_settings, id, ExpiryMinutes);
            }
            catch (Exception ex)
            {
                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStorageGetUrlException, $"{id}\n{ex.Message}");

                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStorageGetUrlException, AzBlobMessages.AzureBlobStorageGetUrlException);

                return null;
            }
        }

        public List<string> GetPrefixedList(ITracable tracer, string prefix, string? taskId = null)
        {
            try
            {
                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.GetPrefixedListFromBlobStorage,
                   string.Format(AzBlobMessages.GetPrefixedListFromBlobStorage, prefix), taskId);

                var items = BlobStorageHelper.ListWithPrefix(_settings, prefix).Result;

                tracer.TraceEvent(Severity.Information,
                    AzBlobCodes.GetPrefixedListFromBlobStorageSuccess,
                    string.Format(AzBlobMessages.GetPrefixedListFromBlobStorageSuccess, items?.Count, prefix), taskId);

                return items;
            }
            catch (Exception ex)
            {
                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStoragePrefixedListException, $"{prefix}\n{ex.Message}", taskId);

                tracer.TraceEvent(Severity.Error,
                    AzBlobCodes.AzureBlobStoragePrefixedListException,
                    string.Format(AzBlobMessages.AzureBlobStoragePrefixedListException, prefix), taskId);

                return null;
            }
        }

        public async Task<List<string>?> GetPrefixedListAsync(ITracable tracer, string prefix, CancellationToken cancellationToken, string? taskId = null)
        {
            try
            {
                return await BlobStorageHelper.ListWithPrefixAsync(_settings, prefix, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                tracer.TraceEvent(Severity.Error, AzBlobCodes.AzureBlobStoragePrefixedListException,
                    $"{prefix}\n{ex.Message}", taskId);
                return null;
            }
        }
    }
}
