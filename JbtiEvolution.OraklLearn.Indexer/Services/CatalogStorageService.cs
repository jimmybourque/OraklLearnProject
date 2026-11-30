using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.Indexer.Services;

public sealed class CatalogStorageService(IStorage storage)
{
    private readonly IStorage _storage = storage;

    public static string ToBookStorageId(Guid bid, bool released = true)
    {
        string suffix = released ? ObjectExtensions.ReleasedMarkdown : ObjectExtensions.InitialMarkdown;
        return $"{bid.ToString().ToLowerInvariant()}.{suffix}";
    }

    public static string ToExamStorageId(Guid eid) =>
        $"{eid.ToString().ToLowerInvariant()}.{ObjectExtensions.ExamJson}";

    public static bool IsExamStorageId(string storageId) =>
        storageId.EndsWith($".{ObjectExtensions.ExamJson}", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// List all books from the catalog storage
    /// </summary>
    public List<Guid> ListContentIds(LogTracer tracer, string fileExtension)
    {
        List<string> storageIds = [.. _storage.GetPrefixedList(tracer, string.Empty)

            // Compare the file extension to determine if it a book: a book is a markdown file.
            .Where(storageId => storageId.EndsWith($".{fileExtension}", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        List<Guid> contentIds = [];

        foreach (var storageId in storageIds)
        {
            if (TryExtractFileId(storageId, out Guid id))
                contentIds.Add(id);
            else
                tracer.TraceEvent(Severity.Information, IndexerCodes.CouldNotExtractContentIdFromStorageId,
                    string.Format(IndexerMessages.CouldNotExtractContentIdFromStorageId, storageId));
        }

        return contentIds;
    }

    public List<string> ListDependenciesContentIds(LogTracer tracer, Guid contentId)
        => _storage.GetPrefixedList(tracer, contentId.ToString().ToLowerInvariant())?
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList()
            ?? [];

    public bool Exists(LogTracer tracer, string storageId) => _storage.Exists(tracer, storageId) == true;

    public string? ReadJson(LogTracer tracer, string storageId) => _storage.ReadJson(tracer, storageId);

    public Stream? ReadStream(LogTracer tracer, string storageId) => _storage.ReadStream(tracer, storageId);

    public void Delete(LogTracer tracer, string storageId) => _storage.Delete(tracer, storageId);

    public void DeleteWithPrefix(LogTracer tracer, string prefix) => _storage.DeleteWithPrefix(tracer, prefix);

    public bool TryReadJson<T>(LogTracer tracer, string storageId, out T? content)
    {
        content = default;

        string json = _storage.ReadJson(tracer, storageId);

        if (string.IsNullOrWhiteSpace(json) || tracer.HasError)
        {
            if (!tracer.Logs.Any(l => l.Severity == Severity.Error))
            {
                tracer.TraceEvent(Severity.Error, IndexerCodes.ReadingJsonFailed1,
                    string.Format(IndexerMessages.ReadingJsonFailed, storageId));
            }

            return false;
        }

        try
        {
            content = JsonTool.To<T>(json);
            return content != null;
        }
        catch (Exception ex)
        {
            tracer.TraceEvent(Severity.Error, IndexerCodes.ContentDeserializationFailed,
                string.Format(IndexerMessages.ContentDeserializationFailed, storageId));

            tracer.TraceEvent(Severity.Error, IndexerCodes.ContentDeserializationFailed, ex.Message);
            return false;
        }
    }

    public bool TryReadBook(LogTracer tracer, Guid bid, out Book? book, bool released = true)
        => TryReadJson(tracer, ToBookStorageId(bid, released), out book);

    public bool TryReadExam(LogTracer tracer, Guid eid, out Exam? exam)
        => TryReadJson(tracer, ToExamStorageId(eid), out exam);

    public bool TryReadContent(LogTracer tracer, IndexingCommandMessage command, out object? content)
    {
        content = null;
        string storageId = command.Content.ResolvedStorageId;

        string json = _storage.ReadJson(tracer, storageId);

        if (json == null || tracer.HasError)
        {
            var errors = tracer.Logs.Where(l => l.Severity == Severity.Error).ToList();

            if (errors.Count == 0)
            {
                tracer.TraceEvent(Severity.Error, IndexerCodes.ReadingJsonFailed1,
                    string.Format(IndexerMessages.ReadingJsonFailed, storageId));

                errors = tracer.Logs.Where(l => l.Severity == Severity.Error).ToList();
            }

            return false;
        }


        Type modelType = command.Content.Kind == IndexingContentKind.Book ? typeof(Book)
            : command.Content.Kind == IndexingContentKind.Exam ? typeof(Exam)
            : throw new Exception($"Unsupported {typeof(IndexingContentKind).Name}.{command.Content.Kind}");

        try
        {
            content = JsonTool.To(json, modelType) ?? throw new JsonException(IndexerMessages.InvalidJsonOrEmpty);
            return true;
        }
        catch (Exception ex)
        {
            tracer.TraceEvent(Severity.Error, IndexerCodes.ContentDeserializationFailed,
                string.Format(IndexerMessages.ContentDeserializationFailed, storageId));

            tracer.TraceEvent(Severity.Error, IndexerCodes.ContentDeserializationFailed, ex.Message);

            return false;
        }
    }

    public async Task<(T, string)> ReadIndex<T>(LogTracer tracer, string storageId)
    {
        ETagJsonStorage? etag = _storage.ReadJsonWithETag(tracer, storageId);

        if (etag?.Json == null || tracer.HasError)
        {
            var errors = tracer.Logs.Where(l => l.Severity == Severity.Error).ToList();

            if (errors.Count == 0)
            {
                tracer.TraceEvent(Severity.Error, IndexerCodes.ReadingJsonFailed2,
                    string.Format(IndexerMessages.ReadingJsonFailed, storageId));

                errors = tracer.Logs.Where(l => l.Severity == Severity.Error).ToList();
            }

            return default;
        }

        try
        {
            T obj = JsonTool.To<T>(etag!.Json) ?? throw new JsonException(IndexerMessages.InvalidJsonOrEmpty);

            return (obj, etag.ETag);
        }
        catch (Exception ex)
        {
            tracer.TraceEvent(Severity.Error, IndexerCodes.ReadingIndexFromStorageException,
                string.Format(IndexerMessages.ReadingIndexFromStorageException, storageId));

            tracer.TraceEvent(Severity.Error, IndexerCodes.ReadingIndexFromStorageException, ex.Message);

            return default;
        }
    }

    public async Task<bool> WriteIndex<T>(LogTracer tracer, T index, string storageId, string eTag)
    {
        string json = JsonTool.From<T>(index);
        return _storage.WriteJsonIfMatch(tracer, storageId, json, eTag) != null;
    }

    public Stream ReadAudio(LogTracer tracer, string storageId)
    {
        Stream stream = _storage.ReadStream(tracer, storageId);

        if (stream == null || tracer.HasError)
        {
            var errors = tracer.Logs.Where(l => l.Severity == Severity.Error).ToList();

            if (errors.Count == 0)
            {
                tracer.TraceEvent(Severity.Error, IndexerCodes.ReadAudioFailed,
                    string.Format(IndexerMessages.ReadAudioFailed, storageId));
            }

            return null;
        }

        return stream;
    }

    public async Task<bool> CanCreateIndexIfNotExist<T>(LogTracer tracer, string storageId)
    {
        bool? result = _storage.Exists(tracer, storageId);

        if (result == null || tracer.HasError)
        {
            var errors = tracer.Logs.Where(l => l.Severity == Severity.Error).ToList();

            if (errors.Count == 0)
            {
                tracer.TraceEvent(Severity.Error, IndexerCodes.CanCreateIndexIfNotExistFailed1,
                    IndexerMessages.CanCreateIndexesIfNotExistFailed);
            }

            return false;
        }


        // Create indexes when they do not exist
        if (result == false)
        {
            T index = Activator.CreateInstance<T>();
            string json = JsonTool.From<T>(index);

            IStorageReference? reference = _storage.WriteJson(tracer, storageId, json);

            if (reference == null || tracer.HasError)
            {
                tracer.TraceEvent(Severity.Error, IndexerCodes.CanCreateIndexIfNotExistFailed2,
                    IndexerMessages.CanCreateIndexesIfNotExistFailed);

                return false;
            }
        }

        return true;
    }

    public bool TryGetContentTitle(LogTracer tracer, Guid id, ContentKinds kind, out string? title)
    {
        title = null;

        if (kind == ContentKinds.Book)
        {
            if (!TryReadBook(tracer, id, out Book? book))
            {
                tracer.TraceEvent(Severity.Error, IndexerCodes.LoadingBookFailed,
                    string.Format(IndexerMessages.LoadingBookFailed, id));

                return false;
            }

            title = book!.Title;
            return true;
        }
        else if (kind == ContentKinds.Exam)
        {
            if (!TryReadExam(tracer, id, out Exam? exam))
            {
                tracer.TraceEvent(Severity.Error, IndexerCodes.LoadingExamFailed,
                     string.Format(IndexerMessages.LoadingExamFailed, id));
                return false;
            }

            title = exam!.Title;
            return true;
        }
        else
            throw new Exception($"Unsupported {typeof(ContentKinds).Name}.{kind}");
    }

    /// <summary>
    /// Attempts to extract the GUID from the content storage ID. A file has a container 
    /// and an ID. The ID consists of the file name (the GUID) and its extension.
    /// </summary>
    /// <example>container/file.extension</example>
    private static bool TryExtractFileId(string storageId, out Guid id)
    {
        string name = storageId.Split('/', StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? string.Empty;
        string prefix = name.Split('.', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
        return Guid.TryParse(prefix, out id);
    }
}
