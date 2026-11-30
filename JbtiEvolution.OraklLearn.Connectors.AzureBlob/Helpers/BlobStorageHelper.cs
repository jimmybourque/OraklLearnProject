using Azure;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob.Models;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using System.Text;

namespace JbtiEvolution.OraklLearn.Connectors.AzureBlob
{
    internal sealed record BlobTextReadResult(string Text, string ETag);

    internal static class BlobStorageHelper
    {
        internal static async Task SetMetadata(BlobSettings settings, string blobName,
            IDictionary<string, string> metadata, string? ifMatch = null)
        {
            BlobContainerClient containerClient = CreateClient(settings);
            BlobClient blobClient = containerClient.GetBlobClient(blobName);
            BlobRequestConditions? conditions = string.IsNullOrWhiteSpace(ifMatch)
                ? null
                : new BlobRequestConditions { IfMatch = new ETag(ifMatch) };

            await blobClient.SetMetadataAsync(metadata, conditions);
        }

        internal static async Task<ETagStorageReference> WriteStream(BlobSettings settings, Stream stream, string blobName,
         bool overwrite, string? contentType, string? contentLanguage, string? filename)
        {
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);
                BlobClient blobClient = containerClient.GetBlobClient(blobName);

                await blobClient.UploadAsync(stream, overwrite: overwrite);

                if (!string.IsNullOrWhiteSpace(contentType) ||
                    !string.IsNullOrWhiteSpace(contentLanguage) ||
                    !string.IsNullOrWhiteSpace(filename))
                    blobClient.SetHttpHeaders(new BlobHttpHeaders
                    {
                        ContentLanguage = contentLanguage,
                        ContentType = contentType,
                        ContentDisposition = !string.IsNullOrWhiteSpace(filename) ? $"filename=\"{filename}\"" : null
                    });

                return new ETagStorageReference($"{blobName}");
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static async Task<Stream> ReadStream(BlobSettings settings, string blobName)
        {
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);
                BlobClient blobClient = containerClient.GetBlobClient(blobName);

                if (!blobClient.Exists())
                    return null;

                return await blobClient.OpenReadAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static async Task<string?> ReadTextAsync(
            BlobSettings settings,
            string blobName,
            CancellationToken cancellationToken)
        {
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);
                BlobClient blobClient = containerClient.GetBlobClient(blobName);

                Response<bool> exists = await blobClient.ExistsAsync(cancellationToken);
                if (!exists.Value)
                    return null;

                Response<BlobDownloadResult> response =
                    await blobClient.DownloadContentAsync(cancellationToken);

                return response.Value.Content.ToString();
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static async Task<IStorageReference> WriteTextAsync(
            BlobSettings settings,
            string blobName,
            string content,
            bool overwrite,
            CancellationToken cancellationToken)
        {
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);
                BlobClient blobClient = containerClient.GetBlobClient(blobName);

                using MemoryStream stream = new(Encoding.UTF8.GetBytes(content));
                await blobClient.UploadAsync(
                    stream,
                    overwrite,
                    cancellationToken);

                await blobClient.SetHttpHeadersAsync(
                    new BlobHttpHeaders { ContentType = "application/json" },
                    cancellationToken: cancellationToken);

                return new ETagStorageReference(blobName);
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static byte[] Read(BlobSettings settings, string blobName)
        {
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);
                BlobClient blobClient = containerClient.GetBlobClient(blobName);

                if (!blobClient.Exists())
                    return null;

                using (BlobDownloadInfo download = blobClient.Download())
                using (MemoryStream ms = new())
                {
                    download.Content.CopyTo(ms);
                    return ms.ToArray();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static BlobTextReadResult ReadTextWithETag(BlobSettings settings, string blobName)
        {
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);
                BlobClient blobClient = containerClient.GetBlobClient(blobName);

                if (!blobClient.Exists())
                    return null;

                var response = blobClient.DownloadContent();
                return new BlobTextReadResult(
                    response.Value.Content.ToString(),
                    response.Value.Details.ETag.ToString());
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static string? ReadETag(BlobSettings settings, string blobName)
        {
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);
                BlobClient blobClient = containerClient.GetBlobClient(blobName);

                if (!blobClient.Exists())
                    return null;

                return blobClient.GetProperties().Value.ETag.ToString();
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static bool Exists(BlobSettings settings, string blobName)
        {
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);
                BlobClient blobClient = containerClient.GetBlobClient(blobName);

                return blobClient.Exists();
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static IStorageReference Write(BlobSettings settings, string blobName, byte[] document, string contentType,
            bool overwrite, string? contentLanguage, string? filename)
        {
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);
                BlobClient blobClient = containerClient.GetBlobClient(blobName);

                using (MemoryStream stream = new(document))
                {
                    blobClient.UploadAsync(stream, overwrite: overwrite).Wait();

                    // Set the HTTP headers
                    BlobHttpHeaders headers = new()
                    {
                        ContentType = contentType,
                        CacheControl = "cache",
                        ContentLanguage = contentLanguage,
                        ContentDisposition = !string.IsNullOrWhiteSpace(filename) ? $"filename=\"{filename}\"" : null
                    };

                    // Apply the headers to the blob
                    blobClient.SetHttpHeadersAsync(headers).Wait();

                    return new ETagStorageReference($"{blobName}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static ETagStorageReference WriteIfMatch(BlobSettings settings, string blobName, byte[] document, string contentType,
            string ifMatchEtag, string? contentLanguage, string? filename)
        {
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);
                BlobClient blobClient = containerClient.GetBlobClient(blobName);

                using MemoryStream stream = new(document);
                BlobUploadOptions options = new()
                {
                    Conditions = new BlobRequestConditions
                    {
                        IfMatch = new ETag(ifMatchEtag)
                    },
                    HttpHeaders = new BlobHttpHeaders
                    {
                        ContentType = contentType,
                        CacheControl = "cache",
                        ContentLanguage = contentLanguage,
                        ContentDisposition = !string.IsNullOrWhiteSpace(filename) ? $"filename=\"{filename}\"" : null
                    }
                };

                var response = blobClient.Upload(stream, options);
                return new ETagStorageReference($"{blobName}", response.Value.ETag.ToString());
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static void Delete(BlobSettings settings, string blobName)
        {
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);
                BlobClient blobClient = containerClient.GetBlobClient(blobName);

                blobClient.DeleteAsync(DeleteSnapshotsOption.IncludeSnapshots).Wait();
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static async Task<int> DeleteWithPrefix(BlobSettings settings, string prefix)
        {
            int count = 0;
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);

                await foreach (var blob in containerClient.GetBlobsAsync(prefix: prefix))
                {
                    BlobClient blobClient = containerClient.GetBlobClient(blob.Name);

                    bool result = await blobClient.DeleteIfExistsAsync();

                    if (!result)
                        throw new Exception($"Failed to delete blob: {blob.Name}");

                    count++;
                }

                return count;
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static async Task<List<string>> ListWithPrefix(BlobSettings settings, string prefix)
        {
            try
            {
                List<string> names = [];
                BlobContainerClient containerClient = CreateClient(settings);

                await foreach (var blob in containerClient.GetBlobsAsync(prefix: prefix))
                    names.Add(blob.Name);

                return names;
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static async Task<List<string>> ListWithPrefixAsync(
            BlobSettings settings,
            string prefix,
            CancellationToken cancellationToken)
        {
            try
            {
                List<string> names = [];
                BlobContainerClient containerClient = CreateClient(settings);

                await foreach (BlobItem blob in containerClient.GetBlobsAsync(
                    prefix: prefix,
                    cancellationToken: cancellationToken))
                {
                    names.Add(blob.Name);
                }

                return names;
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        internal static string GetUrl(BlobSettings settings, string blobName, int expiryMinutes)
        {
            try
            {
                BlobContainerClient containerClient = CreateClient(settings);
                BlobClient blobClient = containerClient.GetBlobClient(blobName);

                StorageSharedKeyCredential sharedKeyCredential = new(settings.AccountName, settings.AccessKey);
                DateTimeOffset expiryTime = DateTimeOffset.UtcNow.AddMinutes(expiryMinutes);

                if (!blobClient.Exists())
                    throw new Exception("Blob does not exist.");

                BlobSasBuilder sasBuilder = new()
                {
                    BlobName = blobName,
                    BlobContainerName = settings.ContainerName,
                    Resource = "b", // "b" means blob resource
                    StartsOn = DateTimeOffset.UtcNow,
                    ExpiresOn = expiryTime
                };

                Uri blobUri = new($"https://{settings.AccountName}.blob.core.windows.net/{settings.ContainerName}/{blobName}");

                sasBuilder.SetPermissions(BlobSasPermissions.Read);
                var sasToken = sasBuilder.ToSasQueryParameters(sharedKeyCredential);

                return $"{blobUri}?{sasToken}";
            }
            catch (Exception ex)
            {
                Console.WriteLine(FormatException(ex));
                throw;
            }
        }

        private static string FormatException(Exception ex)
        {
            StringBuilder sb = new();
            return ex.ToString();
        }

        private static BlobContainerClient CreateClient(BlobSettings settings)
        {
            var connectionString = $"DefaultEndpointsProtocol=https;" +
                $"AccountName={settings.AccountName};AccountKey={settings.AccessKey};" +
                $"EndpointSuffix=core.windows.net";

            BlobServiceClient blobServiceClient = new(connectionString);
            return blobServiceClient.GetBlobContainerClient(settings.ContainerName);
        }
    }
}
