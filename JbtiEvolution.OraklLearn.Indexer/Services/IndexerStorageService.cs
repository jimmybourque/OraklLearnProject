using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;

namespace JbtiEvolution.OraklLearn.Indexer.Services;

public sealed class IndexerStorageService(IStorage storage)
{
    private readonly IStorage _storage = storage;

    public static string BuildIntegrityReportStorageId(DateTime date)
        => $"{ObjectExtensions.IndexerStorage_Reports}/storage-integrity-{date:yyyyMMdd-HHmmss}.json";

    public static string BuildArchiveStorageId(string sourceStorageId)
        => $"{ObjectExtensions.IndexerStorage_RecycleBin}/{sourceStorageId.TrimStart('/')}";

    public bool SaveJsonReport(LogTracer tracer, string storageId, object report)
    {
        string json = JsonTool.From(report);
        LogTracer tracer2 = new();

        bool result = _storage.WriteJson(tracer2, storageId, json, overwrite: true) != null
            && !tracer2.HasError;

        tracer.Logs.AddRange(tracer2.Logs);
        return result;
    }

    public bool SaveJson(LogTracer tracer, string storageId, string json)
        => _storage.WriteJson(tracer, storageId, json, overwrite: true) != null
            && !tracer.HasError;

    public bool SaveStream(LogTracer tracer, string storageId, Stream stream)
    {
        string extension = GetFileExtension(storageId);
        string contentType = GetContentType(extension);
        string storageIdWithoutExtension = storageId[..^(extension.Length + 1)];
        string filename = storageId.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault()
            ?? storageId;

        if (stream.CanSeek)
            stream.Position = 0;

        return _storage.WriteStream(tracer, storageIdWithoutExtension, stream, extension, contentType,
            overwrite: true, filename: filename) != null
            && !tracer.HasError;
    }

    private static string GetFileExtension(string storageId)
    {
        string fileName = storageId.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault()
            ?? storageId;

        int index = fileName.LastIndexOf('.');

        if (index < 0 || index == fileName.Length - 1)
            return "bin";

        return fileName[(index + 1)..];
    }

    private static string GetContentType(string extension) => extension.ToLowerInvariant() switch
    {
        "json" => "application/json",
        "pdf" => "application/pdf",
        "jpeg" => "image/jpeg",
        "jpg" => "image/jpeg",
        "png" => "image/png",
        "mp3" => "audio/mpeg",
        "wav" => "audio/wav",
        "txt" => "text/plain",
        _ => "application/octet-stream"
    };
}
