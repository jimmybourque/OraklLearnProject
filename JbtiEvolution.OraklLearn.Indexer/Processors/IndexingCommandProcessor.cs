using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Indexer.Services;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.Indexer.Processors;

public sealed class IndexingCommandProcessor
{
    private readonly CatalogStorageService _catalogStorage;
    private readonly AudioService _audioService;
    private readonly IndexerSettings _indexerSettings;
    private readonly ServiceBusSettings _serviceBusSettings;

    public IndexingCommandProcessor(
        CatalogStorageService catalogStorage,
        AudioService audioService,
        IOptions<ServiceBusSettings> serviceBusOptions,
        IOptions<IndexerSettings> indexerSettings)
    {
        _catalogStorage = catalogStorage;
        _audioService = audioService;
        _indexerSettings = indexerSettings.Value;
        _serviceBusSettings = serviceBusOptions.Value;
    }

    public async Task<bool> RunCommand(IndexingCommandMessage command, LogTracer tracer)
    {
        switch (command.Action)
        {
            case IndexationAction.Index: return await AddContent(command, tracer);
            case IndexationAction.Unindex: return await RemoveContent(command, tracer);
            default:
                tracer.TraceEvent(Severity.Error,
                    IndexerCodes.ProcessorUnsupportedAction,
                    string.Format(IndexerMessages.ProcessorUnsupportedAction,
                        $"{typeof(IndexationAction).Name}.{JsonCommentHandling.Allow}", GetType().Name));
                return false;
        }
    }


    /// <summary>
    /// Add a book or an exam to the corresponding index.
    /// </summary>
    private async Task<bool> AddContent(IndexingCommandMessage command, LogTracer tracer)
    {
        if (!_catalogStorage.TryReadContent(tracer, command, out object? content))
            return false;

        if (command.Content.Kind == IndexingContentKind.Book && content is Book)
        {
            (BookIndex index, string eTag) = await _catalogStorage.ReadIndex<BookIndex>(tracer, _indexerSettings.BookIndexBlobName);

            bool indexChanged = await AppendBook(tracer, index, content as Book);

            // Idempotente validation
            bool result = !indexChanged
                || await _catalogStorage.WriteIndex(tracer, index, _indexerSettings.BookIndexBlobName, eTag);


            // Send a command to register the user-profile as publisher
            ProfileRelationshipCommandMessage message = new(Guid.NewGuid(), 
                IndexingContentKind.Book,
                command.Content.ContentId, 
                command.Content.UserId, 
                LinkingMode.Publishing, 
                OperationType.Apply, 
                InteractionScope.User);

            await MessageSender.Send(_serviceBusSettings.ConnectionString, _serviceBusSettings.QueueName, message);
            return result;
        }
        else if (command.Content.Kind == IndexingContentKind.Exam && content is Exam)
        {
            (ExamIndex index, string eTag) = await _catalogStorage.ReadIndex<ExamIndex>(tracer, _indexerSettings.ExamIndexBlobName);

            bool indexChanged = AppendExam(index, content as Exam);
            bool result = !indexChanged
                || await _catalogStorage.WriteIndex(tracer, index, _indexerSettings.ExamIndexBlobName, eTag);

            // Send a command to register the user-profile as publisher
            ProfileRelationshipCommandMessage message = new(Guid.NewGuid(), 
                IndexingContentKind.Exam,
                command.Content.ContentId, 
                command.Content.UserId, 
                LinkingMode.Publishing, 
                OperationType.Apply, 
                InteractionScope.User);

            await MessageSender.Send(_serviceBusSettings.ConnectionString, _serviceBusSettings.QueueName, message);
            return result;
        }


        // Unmatched content type
        string error = string.Format(IndexerMessages.IncorrectExpectedContentObject,
            typeof(IndexingContentKind).Name, command.Content.Kind);

        tracer.TraceEvent(Severity.Error, IndexerCodes.IncorrectExpectedContentObject, error);
        return false;
    }


    /// <summary>
    /// Remove a book or an exam from the corresponding index.
    /// </summary>
    private async Task<bool> RemoveContent(IndexingCommandMessage command, LogTracer tracer)
    {
        if (command.Content.Kind == IndexingContentKind.Book)
        {
            (BookIndex index, string eTag) = await _catalogStorage.ReadIndex<BookIndex>(tracer, _indexerSettings.BookIndexBlobName);

            index.Items = [.. index.Items.Where(i => i.BID != command.Content.ContentId)];

            bool result = await _catalogStorage.WriteIndex(tracer, index, _indexerSettings.BookIndexBlobName, eTag);

            // Send a command to register the user-profile as publisher
            ProfileRelationshipCommandMessage message = new(Guid.NewGuid(), 
                IndexingContentKind.Book,
                command.Content.ContentId, 
                command.Content.UserId, 
                LinkingMode.Publishing, 
                OperationType.Remove, 
                InteractionScope.User);

            await MessageSender.Send(_serviceBusSettings.ConnectionString, _serviceBusSettings.QueueName, message);
            return result;
        }
        else if (command.Content.Kind == IndexingContentKind.Exam)
        {
            (ExamIndex index, string eTag) = await _catalogStorage.ReadIndex<ExamIndex>(tracer, _indexerSettings.ExamIndexBlobName);

            index.Items = [.. index.Items.Where(i => i.EID != command.Content.ContentId)];

            bool result = await _catalogStorage.WriteIndex(tracer, index, _indexerSettings.ExamIndexBlobName, eTag);

            // Send a command to register the user-profile as publisher
            ProfileRelationshipCommandMessage message = new(Guid.NewGuid(), 
                IndexingContentKind.Exam,
                command.Content.ContentId, 
                command.Content.UserId, 
                LinkingMode.Publishing, 
                OperationType.Remove, 
                InteractionScope.User);

            await MessageSender.Send(_serviceBusSettings.ConnectionString, _serviceBusSettings.QueueName, message);
            return result;
        }


        // Unmatched content type
        string error = string.Format(IndexerMessages.UnsupportedContentKindForRemoval,
            typeof(IndexingContentKind).Name, command.Content.Kind);

        tracer.TraceEvent(Severity.Error, IndexerCodes.UnsupportedContentKindForRemoval, error);
        return false;
    }


    private async Task<bool> AppendBook(LogTracer tracer, BookIndex index, Book book)
    {
        if (index.Items.Any(item => item.BID == book.Bid))
            return false;

        index.Items.Add(new()
        {
            BID = book.Bid,
            Title = book.Title!,
            Date = book.Created,
            Tags = [.. book.Tags],
            Language = book.Language,
            Author = book.AuthorInfo is null ? "" : $"{book.AuthorInfo.Firstname} {book.AuthorInfo.Lastname}",
            Summary = book.Summary!,
            Chapters = [.. book.Sections.SelectMany(s => s.Chapters.Select(c => c.Title))],
            ReadingTime = book.ReadingTime,
            AudioTime = string.IsNullOrWhiteSpace(book.AudioUri?.Uri) ? null
                : await _audioService.GetMp3DurationAsync(tracer, book.AudioUri.Uri)!
        });

        return true;
    }


    private static bool AppendExam(ExamIndex index, Exam exam)
    {
        if (index.Items.Any(item => item.EID == exam.Eid))
            return false;

        index.Items.Add(new()
        {
            EID = exam.Eid,
            Title = exam.Title!,
            Date = exam.Date.GetValueOrDefault(),
            BID = exam.Bid,
            Language = exam.Language,
            Description = string.Join(" ", exam.Questions.Select(q => q.QuestionText).Where(t => !string.IsNullOrWhiteSpace(t))),
            QuestionTypes = [.. exam.Questions.Select(q => q.Kind).Where(k => !string.IsNullOrWhiteSpace(k)).Distinct(StringComparer.OrdinalIgnoreCase)!],
            QuestionCount = exam.Questions.Count
        });

        return true;
    }

    public async Task CreateIndexesIfNotExist()
    {
        LogTracer tracer = new();

        if (!await _catalogStorage.CanCreateIndexIfNotExist<BookIndex>(tracer, _indexerSettings.BookIndexBlobName)
            || !await _catalogStorage.CanCreateIndexIfNotExist<ExamIndex>(tracer, _indexerSettings.ExamIndexBlobName)
            || !await _catalogStorage.CanCreateIndexIfNotExist<RegistryIndex>(tracer, _indexerSettings.RegistryIndexBlobName))
        {
            throw new ApplicationException(IndexerMessages.AutoCreateIndexesFailed,
                new Exception(JsonTool.From(tracer)));
        }
    }
}
