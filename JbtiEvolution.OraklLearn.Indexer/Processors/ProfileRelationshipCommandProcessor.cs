using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Indexer.Services;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace JbtiEvolution.OraklLearn.Indexer.Processors;

public sealed class ProfileRelationshipCommandProcessor
{
    private readonly CatalogStorageService _catalogStorage;
    private readonly ProfileStorageService _profileStorage;
    private readonly IndexerSettings _indexerSettings;
    private readonly ServiceBusSettings _servicebusSettings;

    public ProfileRelationshipCommandProcessor(
            CatalogStorageService catalogStorage,
            ProfileStorageService profileStorage,
            IOptions<IndexerSettings> indexerSettings,
            IOptions<ServiceBusSettings> servicebusSettings)
    {
        _catalogStorage = catalogStorage;
        _profileStorage = profileStorage;
        _indexerSettings = indexerSettings.Value;
        _servicebusSettings = servicebusSettings.Value;
    }


    public async Task<bool> RunCommand(ProfileRelationshipCommandMessage command, LogTracer tracer)
    {
        return command.Mode switch
        {
            LinkingMode.Publishing => await ProcessPublishing(command, tracer),
            LinkingMode.Linking => await ProcessLinking(command, tracer),
            _ => throw new Exception(string.Format(IndexerMessages.UnsupportedEnumValue, typeof(LinkingMode).Name, command.Mode))
        };
    }


    private async Task<bool> ProcessPublishing(ProfileRelationshipCommandMessage command, LogTracer tracer)
    {
        return command.Operation switch
        {
            OperationType.Apply => await PublishContent(command, tracer),
            OperationType.Remove => await UnpublishContent(command, tracer),
            _ => throw new Exception(string.Format(IndexerMessages.UnsupportedEnumValue, typeof(OperationType).Name, command.Operation))
        };
    }


    private async Task<bool> ProcessLinking(ProfileRelationshipCommandMessage command, LogTracer tracer)
    {
        if (command.Operation == OperationType.Apply)
            return await LinkContent(command, tracer);
        else if (command.Operation == OperationType.Remove)
        {
            if (command.Scope == InteractionScope.User)
                return await UnlinkContentUser(command, tracer);
            else if (command.Scope == InteractionScope.Integrity)
                return await UnlinkContentIntegrity(command, tracer);
            else
                throw new Exception(string.Format(IndexerMessages.UnsupportedEnumValue, typeof(InteractionScope).Name, command.Scope));
        }
        else
            throw new Exception(string.Format(IndexerMessages.UnsupportedEnumValue, typeof(OperationType).Name, command.Operation));
    }


    private async Task<bool> PublishContent(ProfileRelationshipCommandMessage command, LogTracer tracer)
    {
        return await AddEntry(command, tracer, RegistryRelationship.PublishingToCatalog);
    }


    private async Task<bool> UnpublishContent(ProfileRelationshipCommandMessage command, LogTracer tracer)
    {
        (RegistryIndex index, string eTag) = await _catalogStorage
                .ReadIndex<RegistryIndex>(tracer, _indexerSettings.RegistryIndexBlobName);

        if (tracer.HasError)
            return false;

        List<RegistryEntry> entries = [.. index.Entries.Where(e => e.ContentId == command.ContentId)];

        if (entries.Count == 0)
        {
            // Non existing entries do not return a failure: they may be caused
            // by processing the message a second time
            Console.WriteLine(string.Format(
                IndexerMessages.RegistryRemovingFailed, command.ContentId, command.ProfileId));
        }


        foreach (var entry in entries)
        {
            // All user profiles linked to the content must have their access to it revoked
            if (entry.Relationship == RegistryRelationship.LinkingToCatalog)
            {
                // Next, register the profile linked to the book
                ProfileRelationshipCommandMessage message = new(Guid.NewGuid(),
                    command.ContentKind,
                    command.ContentId,
                    entry.ProfileId,
                    LinkingMode.Linking,
                    OperationType.Remove,
                    InteractionScope.Integrity);

                await MessageSender.Send(_servicebusSettings.ConnectionString, _servicebusSettings.QueueName, message);
            }

            index.Entries.Remove(entry);
        }

        index.LastUpdate = DateTime.UtcNow;

        return await _catalogStorage.WriteIndex(tracer, index, _indexerSettings.RegistryIndexBlobName, eTag);
    }


    private async Task<bool> LinkContent(ProfileRelationshipCommandMessage command, LogTracer tracer)
    {
        return await AddEntry(command, tracer, RegistryRelationship.LinkingToCatalog);
    }


    /// <summary>
    /// The user has removed the content from their collection.
    /// </summary>
    private async Task<bool> UnlinkContentUser(ProfileRelationshipCommandMessage command, LogTracer tracer)
    {
        (RegistryIndex index, string eTag) = await _catalogStorage
            .ReadIndex<RegistryIndex>(tracer, _indexerSettings.RegistryIndexBlobName);

        if (tracer.HasError)
            return false;

        List<RegistryEntry> entries = [.. index.Entries.Where(e =>
                e.ContentId == command.ContentId && e.ProfileId == command.ProfileId && e.Relationship == RegistryRelationship.LinkingToCatalog)];

        if (entries.Count == 0)
        {
            // Non existing entries do not return a failure: they may be caused
            // by processing the message a second time
            Console.WriteLine(string.Format(
                IndexerMessages.RegistryRemovingFailed, command.ContentId, command.ProfileId));
        }

        entries.ToList().ForEach(e => index.Entries.Remove(e));

        index.LastUpdate = DateTime.UtcNow;

        return await _catalogStorage.WriteIndex(tracer, index, _indexerSettings.RegistryIndexBlobName, eTag);
    }


    /// <summary>
    /// The publisher has removed the content from the catalog.
    /// Therefore, all users with a link to the content will lose access.
    /// </summary>
    private async Task<bool> UnlinkContentIntegrity(ProfileRelationshipCommandMessage command, LogTracer tracer)
    {
        if (!_profileStorage.TryLoadUserProfile(command.ProfileId, tracer, out UserProfile? profile, out string? eTag))
            return false;


        UserContent? content = profile!.Collection.FirstOrDefault(c => c.Bid == command.ContentId);

        if (content == null)
        {
            // Non existing content does not return a failure: they may be caused
            // by processing the message a second time
            return true;
        }

        profile.Collection.Remove(content);


        // Add an event to the profile
        string contentLabel;
        string title;

        if (command.ContentKind == IndexingContentKind.Book)
        {
            _catalogStorage.TryReadBook(tracer, command.ContentId, out Book? book);

            contentLabel = IndexerMessages.TheBook;
            title = book != null ? book.Title! : IndexerMessages.ContentTitleND;
        }
        else
        {
            _catalogStorage.TryReadExam(tracer, command.ContentId, out Exam? exam);

            contentLabel = IndexerMessages.TheExam;
            title = exam != null ? exam.Title : IndexerMessages.ContentTitleND;
        }


        string reason = string.Format(IndexerMessages.ContentRemovedUnllinkedFromProfile, title, contentLabel);

        ProfileStorageService.AddEvent(profile, command.ContentId, reason);

        if (!_profileStorage.UpdateUserProfile(command.ProfileId, eTag, profile, tracer))
        {
            tracer.TraceEvent(Severity.Error, IndexerCodes.UserProfileUpdateFailed2,
                string.Format(IndexerMessages.UserProfileUpdateFailed, command.ProfileId));
            return false;
        }

        return !tracer.HasError;
    }


    private async Task<bool> AddEntry(ProfileRelationshipCommandMessage command,
        LogTracer tracer, RegistryRelationship relationship)
    {
        (RegistryIndex index, string eTag) = await _catalogStorage
                .ReadIndex<RegistryIndex>(tracer, _indexerSettings.RegistryIndexBlobName);

        if (tracer.HasError)
            return false;

        if (index.Entries.Any(e => e.ContentId == command.ContentId && e.ProfileId == command.ProfileId))
        {
            // Conflicting entries do not return a failure: they may be caused
            // by processing the message a second time

            Console.WriteLine(string.Format(
                IndexerMessages.RegistryAddingFailed, command.ContentId, command.ProfileId));
            return true;
        }

        index.Entries.Add(new RegistryEntry()
        {
            ContentId = command.ContentId,
            ProfileId = command.ProfileId,
            Relationship = relationship
        });

        index.LastUpdate = DateTime.UtcNow;

        return await _catalogStorage.WriteIndex(tracer, index, _indexerSettings.RegistryIndexBlobName, eTag);
    }
}
