using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.Catalog.Services;

public sealed class CatalogStorageService(IStorage storage)
{
    private readonly IStorage _storage = storage;

    public async Task<string?> ReadETag(LogTracer tracer, string storageId)
    {
        string? etag = _storage.ReadETag(tracer, storageId);
        if (string.IsNullOrEmpty(etag) || tracer.HasError)
        {
            var errors = tracer.Logs.Where(l => l.Severity == Severity.Error).ToList();
            if (errors.Count == 0)
            {
                tracer.TraceEvent(Severity.Error, CatalogCodes.ReadingEtagFailed,
                    string.Format(CatalogMessages.ReadingEtagFailed, storageId));
                errors = tracer.Logs.Where(l => l.Severity == Severity.Error).ToList();
            }
            return null;
        }

        return etag;
    }

    public async Task<(T, string)> ReadIndex<T>(LogTracer tracer, string storageId)
    {
        ETagJsonStorage? etag = _storage.ReadJsonWithETag(tracer, storageId);

        if (etag?.Json == null || tracer.HasError)
        {
            var errors = tracer.Logs.Where(l => l.Severity == Severity.Error).ToList();

            if (errors.Count == 0)
            {
                tracer.TraceEvent(Severity.Error, CatalogCodes.ReadingJsonFailed,
                    string.Format(CatalogMessages.ReadingJsonFailed, storageId));

                errors = tracer.Logs.Where(l => l.Severity == Severity.Error).ToList();
            }

            return default;
        }

        try
        {
            T obj = JsonTool.To<T>(etag!.Json) ?? throw new JsonException(CatalogMessages.InvalidJsonOrEmpty);

            return (obj, etag.ETag);
        }
        catch (Exception ex)
        {
            tracer.TraceEvent(Severity.Error, CatalogCodes.ReadingIndexFromStorageException,
                string.Format(CatalogMessages.ReadingIndexFromStorageException, storageId));

            tracer.TraceEvent(Severity.Error, CatalogCodes.ReadingIndexFromStorageException, ex.Message);

            return default;
        }
    }
}