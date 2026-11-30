using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Indexer.Models;
using JbtiEvolution.OraklLearn.Indexer.Services;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace JbtiEvolution.OraklLearn.Indexer.Processors;

public sealed class DataIntegrityProcessor(
    CatalogStorageService catalogStorage,
    ProfileStorageService profileStorage,
    IndexerStorageService indexerStorage,
    StorageMutex mutex,
    IOptions<Configuration.IndexerSettings> indexerSettings)
{
    private readonly CatalogStorageService _catalogStorage = catalogStorage;
    private readonly ProfileStorageService _profileStorage = profileStorage;
    private readonly IndexerStorageService _indexerStorage = indexerStorage;
    private readonly Configuration.IndexerSettings _indexerSettings = indexerSettings.Value;

    private readonly List<Guid> _catalogSanitizationIDs = [];
    private readonly IntegrityReport _report = new();

    public async Task Run(CancellationToken cancellationToken)
    {
        if (!await mutex.TryAcquiredLockAsync(cancellationToken))
            return;

        try
        {
            if (!await WaitInstances(cancellationToken))
                return;

            // Do not change the order

            if (!cancellationToken.IsCancellationRequested)
                await ProcessIntegrityStoredBooks(cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
                await ProcessIntegrityBookIndex(cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
                await ProcessIntegrityExamIndex(cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
                await ProcessIntegrityRegistryIndex(cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
                await ProcessIntegrityFromStorageFiles(cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
                await ProcessIntegrityProfiles(cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
                await ProcessSanitizationIDs(cancellationToken);

            GenerateReport();
        }
        finally
        {
            await mutex.TryReleaseLockAsync(CancellationToken.None);
        }
    }


    private async Task<bool> WaitInstances(CancellationToken cancellationToken)
    {
        WriteOutput(string.Format(IndexerMessages.DataIntegrityWaitingInstancesLocked, mutex.MutexID));

        int timeInc = 0;
        while (!await mutex.AreInstancesLockedAsync(cancellationToken))
        {
            timeInc++;

            await Task.Delay(1000, cancellationToken);

            if (cancellationToken.IsCancellationRequested)
                return false;

            if (timeInc % 10 == 0)
                WriteOutput(string.Format(IndexerMessages.DataIntegrityWaitingInstancesLocked, mutex.MutexID));
        }

        return true;
    }


    /// <summary>
    /// Ensures that dependency files related to books are verified.
    /// </summary>
    public Task ProcessIntegrityStoredBooks(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _report.Started(IndexerCodes.Step_StoredBooksIntegrityCheck, IndexerMessages.Step_StoredBooksIntegrityCheck);

        try
        {
            List<Guid> bookIds = _catalogStorage.ListContentIds(_report.Tracer, ObjectExtensions.ReleasedMarkdown);

            foreach (Guid bookId in bookIds)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ProcessDependencyIntegrityBook(bookId, cancellationToken);
            }
        }
        finally
        {
            _report.Stopped(IndexerCodes.Step_StoredBooksIntegrityCheck, IndexerMessages.Step_StoredBooksIntegrityCheck);
        }

        return Task.CompletedTask;
    }


    /// <summary>
    /// Ensures that all dependency files related to a book are verified. All files must 
    /// exist; otherwise, the book and its dependencies are archived.
    /// </summary>
    private void ProcessDependencyIntegrityBook(Guid bookId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        string storageId = $"{bookId.ToString().ToLowerInvariant()}.{ObjectExtensions.ReleasedMarkdown}";

        if (!_catalogStorage.TryReadJson(_report.Tracer, storageId, out Book? book))
        {
            string text1 = string.Format(IndexerMessages.Report_InvalidOrUnreadableBookFile, bookId);

            IntegrityReportEntry<Guid> entry = AppendReportEntry(_report.InconsistentBooks, bookId);
            entry.Error(text1);
            Console.WriteLine(text1);

            ArchiveContentFilesArtifacts(bookId, entry);
            return;
        }

        List<string> references = [];

        foreach (string reference in EnumerateStoredDependencies(book).Distinct(StringComparer.OrdinalIgnoreCase))
            if (!_catalogStorage.Exists(_report.Tracer, reference))
                references.Add(reference);

        // Stop here if the book passes the integrity check.
        if (references.Count == 0)
            return;

        // Otherwise it is deleted!
        IntegrityReportEntry<Guid> report = AppendReportEntry(_report.InconsistentBooks, book.Bid);

        string text2 = string.Format(IndexerMessages.Report_BookMissingChildFiles, book.Bid);
        report.Error(text2);
        Console.WriteLine(text2);

        // Delete the book because it has failed
        ArchiveContentFilesArtifacts(book.Bid, report);
    }


    /// <summary>
    /// Ensures that indexed books exist in storage; otherwise, the reference is removed.
    /// </summary>
    public async Task ProcessIntegrityBookIndex(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _report.Started(IndexerCodes.Step_BookIndexIntegrityCheck, IndexerMessages.Step_BookIndexIntegrityCheck);

        try
        {
            (BookIndex index, string eTag) = await _catalogStorage
                .ReadIndex<BookIndex>(_report.Tracer, _indexerSettings.BookIndexBlobName);

            if (index == null || string.IsNullOrWhiteSpace(eTag))
                return;

            bool hasChanged = false;

            // Remove entries that do not have associated content
            foreach (BookIndexEntry item in index.Items.ToList())
            {
                cancellationToken.ThrowIfCancellationRequested();
                string storageId = CatalogStorageService.ToBookStorageId(item.BID);

                if (_catalogStorage.Exists(_report.Tracer, storageId))
                    continue;

                index.Items.Remove(item);
                hasChanged = true;

                string text = string.Format(IndexerMessages.Report_DeleteBookContent, storageId);
                AppendReportEntry(_report.ChildlessIndexedBooks, item.BID).Error(text);
                Console.WriteLine(text);
            }

            if (!hasChanged)
                return;

            // Update the index when change was applied
            index.LastUpdate = DateTime.UtcNow;

            if (!await _catalogStorage.WriteIndex(_report.Tracer, index, _indexerSettings.BookIndexBlobName, eTag))
            {
                _report.Tracer.TraceEvent(Severity.Error, IndexerCodes.CatalogStorageService,
                    string.Format(IndexerMessages.UpdatingBookIndexFailed, _indexerSettings.BookIndexBlobName));
            }
        }
        finally
        {
            _report.Stopped(IndexerCodes.Step_BookIndexIntegrityCheck, IndexerMessages.Step_BookIndexIntegrityCheck);
        }
    }


    /// <summary>
    /// Ensures that indexed exams exist in storage; otherwise, the reference is removed.
    /// </summary>
    public async Task ProcessIntegrityExamIndex(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _report.Started(IndexerCodes.Step_ExamIndexIntegrityCheck, IndexerMessages.Step_ExamIndexIntegrityCheck);

        try
        {
            (ExamIndex index, string eTag) = await _catalogStorage
                .ReadIndex<ExamIndex>(_report.Tracer, _indexerSettings.ExamIndexBlobName);

            if (index == null || string.IsNullOrWhiteSpace(eTag))
                return;

            bool hasChanged = false;

            // Remove entries that do not have associated content
            foreach (ExamIndexEntry item in index.Items.ToList())
            {
                cancellationToken.ThrowIfCancellationRequested();
                string storageId = CatalogStorageService.ToExamStorageId(item.EID);

                if (_catalogStorage.Exists(_report.Tracer, storageId))
                    continue;

                index.Items.Remove(item);
                hasChanged = true;

                string text = string.Format(IndexerMessages.Report_DeleteExamContent, storageId);
                AppendReportEntry(_report.ChildlessIndexedExams, item.EID).Information(text);
                Console.WriteLine(text);
            }

            if (!hasChanged)
                return;

            // Update the index when change was applied
            index.LastUpdate = DateTime.UtcNow;

            if (!await _catalogStorage.WriteIndex(_report.Tracer, index, _indexerSettings.ExamIndexBlobName, eTag))
            {
                _report.Tracer.TraceEvent(Severity.Error, IndexerCodes.UpdatingExamIndexFailed,
                    string.Format(IndexerMessages.UpdatingExamIndexFailed, _indexerSettings.ExamIndexBlobName));
            }
        }
        finally
        {
            _report.Stopped(IndexerCodes.Step_ExamIndexIntegrityCheck, IndexerMessages.Step_ExamIndexIntegrityCheck);
        }
    }


    private async Task ProcessIntegrityRegistryIndex(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _report.Started(IndexerCodes.Step_RegistryIndexIntegrityCheck, IndexerMessages.Step_RegistryIndexIntegrityCheck);

        try
        {
            HashSet<Guid> indexedBookIds = await LoadIndexedBIDs();
            HashSet<Guid> indexedExamIds = await LoadIndexedEIDs();

            (RegistryIndex registryIndex, string registryETag) = await _catalogStorage.ReadIndex<RegistryIndex>(
                _report.Tracer, _indexerSettings.RegistryIndexBlobName);

            List<string> profileStorageIds = [.. _profileStorage.LoadProfileList(_report.Tracer).Select(p => p.UserId)];

            bool registryIndexChanged = false;

            foreach (RegistryEntry entry in registryIndex.Entries.ToList())
            {
                cancellationToken.ThrowIfCancellationRequested();

                if ((!indexedBookIds.Contains(entry.ContentId) && !indexedExamIds.Contains(entry.ContentId))
                    || !profileStorageIds.Contains(entry.ProfileId))
                {
                    // Remove the entry if the content is not indexed in the registry or the profile does not exist
                    registryIndex.Entries.Remove(entry);
                    registryIndexChanged = true;

                    string error = string.Format(IndexerMessages.Report_InconsistentRelationship,
                        entry.Relationship, entry.ContentId, entry.ProfileId);

                    AppendReportEntry(_report.InconsistentProfiles, entry.ProfileId).Information(error);
                    Console.WriteLine(error);
                }
            }

            if (registryIndexChanged)
                await _catalogStorage.WriteIndex(_report.Tracer, registryIndex, _indexerSettings.RegistryIndexBlobName, registryETag);
        }
        finally
        {
            _report.Stopped(IndexerCodes.Step_RegistryIndexIntegrityCheck, IndexerMessages.Step_RegistryIndexIntegrityCheck);
        }
    }


    /// <summary>
    /// Reviews all user profiles to ensure that their collections are valid.
    /// </summary>
    public async Task ProcessIntegrityProfiles(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _report.Started(IndexerCodes.Step_ProfileIntegrityCheck, IndexerMessages.Step_ProfileIntegrityCheck);

        try
        {
            HashSet<Guid> indexedBookIds = await LoadIndexedBIDs();
            HashSet<Guid> indexedExamIds = await LoadIndexedEIDs();

            (RegistryIndex registryIndex, string registryETag) = await _catalogStorage.ReadIndex<RegistryIndex>(
                _report.Tracer, _indexerSettings.RegistryIndexBlobName);

            bool registryIndexChanged = false;

            foreach (string storageId in _profileStorage.ListProfileStorageIds(_report.Tracer))
            {
                cancellationToken.ThrowIfCancellationRequested();
                ProcessIntegrityProfile(storageId, indexedBookIds, indexedExamIds, cancellationToken);
                ProcessPublishedContent(storageId, indexedBookIds, indexedExamIds, registryIndex, cancellationToken, ref registryIndexChanged);
            }

            if (registryIndexChanged)
                await _catalogStorage.WriteIndex(_report.Tracer, registryIndex, _indexerSettings.RegistryIndexBlobName, registryETag);
        }
        finally
        {
            _report.Stopped(IndexerCodes.Step_ProfileIntegrityCheck, IndexerMessages.Step_ProfileIntegrityCheck);
        }
    }


    /// <summary>
    /// Remove published and indexed flags for content no longer indexed.
    /// </summary>
    private void ProcessPublishedContent(string profileStorageId,
        HashSet<Guid> indexedBookIds, HashSet<Guid> indexedExamIds,
        RegistryIndex registryIndex,
        CancellationToken cancellationToken, ref bool registryIndexChanged)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_profileStorage.TryLoadUserProfileByStorageId(profileStorageId, _report.Tracer,
            out UserProfile? profile, out string? eTag))
            return;

        bool profileChanged = false;


        // Remove published and indexed flags for content no longer indexed.
        foreach (UserContent item in profile!.Collection.ToList())
        {
            cancellationToken.ThrowIfCancellationRequested();

            string itemLabel = (item.Kind == ContentKinds.Book ? IndexerMessages.TheBook : IndexerMessages.TheExam);
            string reason, error;

            bool isBookIndexed = (item.Kind == ContentKinds.Book) && indexedBookIds.Contains(item.Bid);
            bool isExamIndexed = (item.Kind == ContentKinds.Exam) && indexedExamIds.Contains(item.Bid);

            if (!item.IsPublished && !item.IsCatalogLinked)
            {
                RegistryEntry? entry = registryIndex.Entries.FirstOrDefault(e => e.ContentId == item.Bid && e.ProfileId == profile.UserId);

                if (entry == null)
                    continue;

                reason = string.Format(IndexerMessages.Report_RelationshipRemoved, entry.Relationship);
                error = string.Format(IndexerMessages.Report_RelationshipChangedError, itemLabel, item.Title, item.Bid, reason);

                registryIndex.Entries.Remove(entry);
                registryIndexChanged = true;
            }
            else if (isBookIndexed || isExamIndexed)
            {
                // 1. If the profile-content is indexed, review the profile index relationship.

                RegistryEntry? entry = registryIndex.Entries.FirstOrDefault(e => e.ContentId == item.Bid && e.ProfileId == profile.UserId);

                if (entry != null)
                {
                    // Fix any mistake
                    if (item.IsPublished && entry.Relationship != RegistryRelationship.PublishingToCatalog)
                    {
                        reason = string.Format(IndexerMessages.Report_RelationshipChanged, entry.Relationship, RegistryRelationship.PublishingToCatalog);
                        error = string.Format(IndexerMessages.Report_RelationshipChangedError, itemLabel, item.Title, item.Bid, reason);

                        entry.Relationship = RegistryRelationship.PublishingToCatalog;
                        item.IsCatalogLinked = false;
                    }
                    else if (item.IsCatalogLinked && entry.Relationship != RegistryRelationship.LinkingToCatalog)
                    {
                        reason = string.Format(IndexerMessages.Report_RelationshipChanged, entry.Relationship, RegistryRelationship.LinkingToCatalog);
                        error = string.Format(IndexerMessages.Report_RelationshipChangedError, itemLabel, item.Title, item.Bid, reason);

                        entry.Relationship = RegistryRelationship.LinkingToCatalog;
                        item.IsPublished = false;
                    }
                    else
                        continue;
                }
                else
                {
                    // Create the relationship if non existing
                    item.IsCatalogLinked = !item.IsPublished;

                    RegistryEntry newEntry = new RegistryEntry()
                    {
                        Relationship = item.IsPublished ? RegistryRelationship.PublishingToCatalog : RegistryRelationship.LinkingToCatalog,
                        ContentId = item.Bid,
                        ProfileId = profile.UserId
                    };

                    registryIndex.Entries.Add(newEntry);
                    registryIndexChanged = true;

                    reason = string.Format(IndexerMessages.Report_RelationshipCreated, newEntry.Relationship);
                    error = string.Format(IndexerMessages.Report_RelationshipChangedError, itemLabel, item.Title, item.Bid, reason);
                }
            }
            else if (item.IsPublished)
            {
                // If not indexed, remove the publishing flag
                item.IsPublished = false;
                item.IsCatalogLinked = false;

                reason = string.Format(IndexerMessages.ProfileItemNotPublished, itemLabel, item.Title);
                error = string.Format(IndexerMessages.Report_UpdatedProfileContent, itemLabel, item.Title, item.Bid, reason);
            }
            else
            {
                // If not indexed, remove the content link flag
                profile.Collection.Remove(item);

                reason = string.Format(IndexerMessages.ProfileItemRemovedReason, itemLabel, item.Title,
                    IndexerMessages.ProfileFileContentsNotIndexed);
                error = string.Format(IndexerMessages.Report_RemovedProfileContent, itemLabel, item.Title, item.Bid, reason);
            }

            AppendReportEntry(_report.InconsistentProfiles, profile.UserId).Information(error);
            Console.WriteLine(error);

            ProfileStorageService.AddEvent(profile, item.Bid, reason);
            profileChanged = true;
        }

        if (!profileChanged)
            return;

        // Update the profile when change was applied
        if (!_profileStorage.UpdateUserProfileByStorageId(profileStorageId, eTag!, profile, _report.Tracer))
        {
            string updateFailure = string.Format(IndexerMessages.UserProfileUpdateFailed, profileStorageId);
            _report.Tracer.TraceEvent(Severity.Error, IndexerCodes.UserProfileUpdateFailed5, updateFailure);
            AppendReportEntry(_report.InconsistentProfiles, profile.UserId).Error(updateFailure);
            Console.WriteLine(updateFailure);
        }
    }


    /// <summary>
    /// Reviews the user profile to ensure that books and exams:
    /// 1. Exist in storage.
    /// 2. If the content is flagged as IsCatalogLinked, are actually indexed in the related index file.
    /// </summary>
    private void ProcessIntegrityProfile(string profileStorageId,
        HashSet<Guid> indexedBookIds, HashSet<Guid> indexedExamIds,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_profileStorage.TryLoadUserProfileByStorageId(profileStorageId, _report.Tracer,
            out UserProfile? profile, out string? eTag))
            return;

        bool profileChanged = false;

        // Remove entries that do not have associated indexed content
        foreach (UserContent item in profile!.Collection.ToList())
        {
            cancellationToken.ThrowIfCancellationRequested();

            bool isStorageFailure = item.Kind == ContentKinds.Book
                ? !_catalogStorage.Exists(_report.Tracer, CatalogStorageService.ToBookStorageId(item.Bid))
                : !_catalogStorage.Exists(_report.Tracer, CatalogStorageService.ToExamStorageId(item.Bid));

            string itemLabel = (item.Kind == ContentKinds.Book ? IndexerMessages.TheBook : IndexerMessages.TheExam);
            string reason;

            if (isStorageFailure)
            {
                reason = string.Format(IndexerMessages.ProfileItemRemovedReason, itemLabel, item.Title,
                    IndexerMessages.ProfileItemNotFoundInStorage);

                // Add the content ID to the sanitization phase to ensure no artifacts remain in storage
                _catalogSanitizationIDs.Add(item.Bid);
            }
            else
            {
                bool isBookIndexFailure = (item.IsCatalogLinked && item.Kind == ContentKinds.Book) && !indexedBookIds.Contains(item.Bid);
                bool isExamIndexFailure = (item.IsCatalogLinked && item.Kind == ContentKinds.Exam) && !indexedExamIds.Contains(item.Bid);

                if (!isBookIndexFailure && !isExamIndexFailure)
                    continue;

                reason = string.Format(IndexerMessages.ProfileItemRemovedReason, itemLabel, item.Title,
                    IndexerMessages.ProfileFileContentsNotFoundInIndex);
            }

            ProfileStorageService.AddEvent(profile, item.Bid, reason);
            profile.Collection.Remove(item);
            profileChanged = true;

            string error = string.Format(IndexerMessages.Report_RemovedProfileContent, itemLabel, item.Title, item.Bid, reason);
            AppendReportEntry(_report.InconsistentProfiles, profile.UserId).Information(error);
            Console.WriteLine(error);
        }

        if (!profileChanged)
            return;

        // Update the profile when change was applied
        if (!_profileStorage.UpdateUserProfileByStorageId(profileStorageId, eTag!, profile, _report.Tracer))
        {
            string updateFailure = string.Format(IndexerMessages.UserProfileUpdateFailed, profileStorageId);
            _report.Tracer.TraceEvent(Severity.Error, IndexerCodes.UserProfileUpdateFailed3, updateFailure);
            AppendReportEntry(_report.InconsistentProfiles, profile.UserId).Error(updateFailure);
            Console.WriteLine(updateFailure);
        }
    }


    /// <summary>
    /// Ensures that all book and exam files present in storage are referenced either 
    /// by an index and/or by a user profile.
    /// </summary>
    private async Task ProcessIntegrityFromStorageFiles(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _report.Started(IndexerCodes.Step_StorageIntegrityCheck, IndexerMessages.Step_StorageIntegrityCheck);

        try
        {
            // Get the indexed content IDs by index
            HashSet<Guid> indexedBookIds = await LoadIndexedBIDs();
            HashSet<Guid> indexedExamIds = await LoadIndexedEIDs();

            // Get the profile list
            List<UserProfile> profiles = _profileStorage.LoadProfileList(_report.Tracer);

            // Get the associated contents IDs having any owner
            Dictionary<Guid, List<UserProfile>> bookOwners = BuildContentOwnerLookup(profiles, ContentKinds.Book);
            Dictionary<Guid, List<UserProfile>> examOwners = BuildContentOwnerLookup(profiles, ContentKinds.Exam);

            // Get the books and exams IDs from the storage
            List<Guid> storedBookIds = _catalogStorage.ListContentIds(_report.Tracer, ObjectExtensions.ReleasedMarkdown);
            List<Guid> storedExamIds = _catalogStorage.ListContentIds(_report.Tracer, ObjectExtensions.ExamJson);

            ProcessIntegrityFromStorageContentKind(ContentKinds.Book, indexedBookIds, bookOwners, storedBookIds, cancellationToken);
            ProcessIntegrityFromStorageContentKind(ContentKinds.Exam, indexedExamIds, examOwners, storedExamIds, cancellationToken);
        }
        finally
        {
            _report.Stopped(IndexerCodes.Step_StorageIntegrityCheck, IndexerMessages.Step_StorageIntegrityCheck);
        }
    }


    /// <summary>
    /// After all processing steps have run, any file related to a book or an exam for which the corresponding book 
    /// file or exam file does not exist is considered a residual file and must be removed from the catalog.
    /// </summary>
    private async Task ProcessSanitizationIDs(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _report.Started(IndexerCodes.Step_Sanitization, IndexerMessages.Step_Sanitization);

        try
        {
            if (_catalogSanitizationIDs.Count == 0)
                return;

            foreach (Guid contentId in _catalogSanitizationIDs)
            {
                cancellationToken.ThrowIfCancellationRequested();

                IntegrityReportEntry<Guid> entry = AppendReportEntry(_report.Sanitization, contentId);
                entry.Information(string.Format(IndexerMessages.Report_SanitizingContentId, contentId));

                if (!ArchiveContentFilesArtifacts(contentId, entry))
                {
                    entry.Error(string.Format(IndexerMessages.Report_SanitizingContentIdFailed, contentId));
                }
            }
        }
        finally
        {
            _report.Stopped(IndexerCodes.Step_Sanitization, IndexerMessages.Step_Sanitization);
        }
    }


    /// <summary>
    /// Ensures that all content-kind present in storage are referenced either 
    /// by an index and/or by a user profile.
    /// </summary>
    private void ProcessIntegrityFromStorageContentKind(ContentKinds contentKind,
        HashSet<Guid> indexedContentIds, Dictionary<Guid, List<UserProfile>> contentOwners, List<Guid> storageIds,
        CancellationToken cancellationToken)
    {
        string kindLabel = contentKind == ContentKinds.Book
            ? IndexerMessages.TheBook : contentKind == ContentKinds.Exam
            ? IndexerMessages.TheExam : "[??]";

        foreach (Guid contentId in storageIds)
        {
            cancellationToken.ThrowIfCancellationRequested();

            bool isIndexed = indexedContentIds.Contains(contentId);
            bool hasOwner = contentOwners.TryGetValue(contentId, out List<UserProfile>? owners) && owners.Count > 0;
            bool hasMultipleOwners = owners?.Count > 1;
            bool isOrphaned = !isIndexed && !hasOwner;

            if (isOrphaned)
            {
                string error = string.Format(IndexerMessages.OrphanedStoredContentFile, kindLabel, contentId);

                IntegrityReportEntry<Guid> report = AppendReportEntry(_report.OrphanedBooks, contentId);
                report.Information(error);

                Console.WriteLine(error);

                ArchiveContentFilesArtifacts(contentId, report);
            }

            if (hasMultipleOwners)
            {
                string users = string.Join(", ", owners.Select(ow => ow.UserId));
                string error = string.Format(IndexerMessages.MultipleContentOwnersDetected, kindLabel, contentId, users);

                IntegrityReportEntry<Guid> report = AppendReportEntry(_report.OwnershipRevocations, contentId);
                report.Information(error);

                Console.WriteLine(error);

                if (!_catalogStorage.TryGetContentTitle(_report.Tracer, contentId, contentKind, out string? title))
                {
                    // Add the content ID to the sanitization phase to ensure no artifacts remain in storage
                    _catalogSanitizationIDs.Add(contentId);

                    continue;
                }

                foreach (var owner in owners)
                {
                    string profileKey = new ProfileIdentity(owner.TenantId, owner.ObjectId).StorageKey;

                    if (!_profileStorage.TryLoadUserProfile(profileKey, _report.Tracer, out UserProfile? profile, out string? eTag))
                        continue;

                    profile!.Collection.Where(c => c.Bid.Equals(contentId))
                        .ToList()
                        .ForEach(c => { c.IsPublished = false; c.IsCatalogLinked = true; });

                    profile.Events.Add(new UserProfileEvent()
                    {
                        AdminId = IndexerMessages.IntegrityService,
                        Date = DateTime.Now,
                        TransactionId = contentId,
                        Message = string.Format(IndexerMessages.Indexer_EventMultipleOwners, kindLabel, title, contentId)
                    });

                    if (!_profileStorage.UpdateUserProfile(profileKey, eTag, profile, _report.Tracer))
                    {
                        _report.Tracer.TraceEvent(Severity.Error,
                            IndexerCodes.UserProfileUpdateFailed4,
                            string.Format(IndexerMessages.UserProfileUpdateFailed, profileKey));
                    }
                }
            }
        }
    }


    /// <summary>
    /// Builds the list of all indexed books from the index file.
    /// </summary>
    private async Task<HashSet<Guid>> LoadIndexedBIDs()
    {
        (BookIndex index, string eTag) = await _catalogStorage
            .ReadIndex<BookIndex>(_report.Tracer, _indexerSettings.BookIndexBlobName);

        return index?.Items?.Select(i => i.BID).ToHashSet() ?? [];
    }


    /// <summary>
    /// Builds the list of all indexed exams from the index file.
    /// </summary>
    private async Task<HashSet<Guid>> LoadIndexedEIDs()
    {
        (ExamIndex index, string eTag) = await _catalogStorage
            .ReadIndex<ExamIndex>(_report.Tracer, _indexerSettings.ExamIndexBlobName);

        return index?.Items?.Select(i => i.EID).ToHashSet() ?? [];
    }


    /// <summary>
    /// Builds the list of books or exams with their associated owners. A book should have only 
    /// one owner, but if multiple owners are defined, they are listed along with the content ID.
    /// </summary>
    private static Dictionary<Guid, List<UserProfile>>
        BuildContentOwnerLookup(IEnumerable<UserProfile> profiles, ContentKinds kind)
    {
        Dictionary<Guid, List<UserProfile>> lookup = [];

        foreach (UserProfile profile in profiles)
        {
            foreach (Guid bid in profile.Collection
                .Where(item => item.Kind == kind && !item.IsCatalogLinked)
                .Select(item => item.Bid)
                .Distinct())
            {
                if (!lookup.TryGetValue(bid, out List<UserProfile>? owners))
                {
                    owners = [];
                    lookup[bid] = owners;
                }

                owners.Add(profile);
            }
        }

        return lookup;
    }


    /// <summary>
    /// Returns the list of all URIs for the book's dependency files.
    /// </summary>
    private static IEnumerable<string> EnumerateStoredDependencies(Book book)
    {
        if (!string.IsNullOrWhiteSpace(book.ImageUri?.Uri))
            yield return book.ImageUri.Uri;

        if (!string.IsNullOrWhiteSpace(book.AudioSummaryUri?.Uri))
            yield return book.AudioSummaryUri.Uri;

        if (!string.IsNullOrWhiteSpace(book.AudioUri?.Uri))
            yield return book.AudioUri.Uri;

        if (!string.IsNullOrWhiteSpace(book.AudioTitleUri?.Uri))
            yield return book.AudioTitleUri.Uri;

        foreach (Section section in book.Sections ?? [])
        {
            if (!string.IsNullOrWhiteSpace(section.AudioUri?.Uri))
                yield return section.AudioUri.Uri;

            foreach (Chapter chapter in section.Chapters ?? [])
            {
                if (!string.IsNullOrWhiteSpace(chapter.ImageUri?.Uri))
                    yield return chapter.ImageUri.Uri;

                if (!string.IsNullOrWhiteSpace(chapter.AudioUri?.Uri))
                    yield return chapter.AudioUri.Uri;

                foreach (StorageUri chunk in chapter.AudioChunkUris ?? [])
                {
                    if (!string.IsNullOrWhiteSpace(chunk?.Uri))
                        yield return chunk.Uri;
                }
            }
        }
    }


    /// <summary>
    /// Archives all files related to the book (BID).
    /// </summary>
    private bool ArchiveContentFilesArtifacts(Guid bid, IntegrityReportEntry<Guid> report)
    {
        List<string> storageIds = _catalogStorage
            .ListDependenciesContentIds(_report.Tracer, bid)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
            .ToList();

        bool hasFailure = false;

        foreach (string storageId in storageIds)
        {
            if (!TryArchiveStorageId(storageId, out string archiveStorageId))
            {
                report.Error(string.Format(IndexerMessages.Report_MovingStoredFileFailure, storageId));
                hasFailure = true;
                continue;
            }

            report.Information(
                string.Format(IndexerMessages.MovedFileToArchiveStorage, storageId, archiveStorageId));
        }

        return hasFailure;
    }


    /// <summary>
    /// Archives a single file (storageId).
    /// </summary>
    private bool TryArchiveStorageId(string storageId, out string archiveStorageId)
    {
        bool _Copy(string storageId, string archiveStorageId)
        {
            using Stream? stream = _catalogStorage.ReadStream(_report.Tracer, storageId);

            if (stream == null)
                return false;

            return _indexerStorage.SaveStream(_report.Tracer, archiveStorageId, stream);
        }

        // Copy the source file to the destination
        archiveStorageId = IndexerStorageService.BuildArchiveStorageId(storageId);
        bool archived = _Copy(storageId, archiveStorageId);

        if (!archived)
            return false;


        // Delete the source
        LogTracer deleteTracer = new();
        _catalogStorage.Delete(deleteTracer, storageId);

        if (deleteTracer.HasError)
        {
            deleteTracer.Logs.Where(l => l.Severity == Severity.Error)
                .ToList()
                .ForEach(l => _report.Tracer.TraceEvent(l.Severity, l.Code, l.Text));

            _report.Tracer.TraceEvent(Severity.Error, IndexerCodes.ReadingJsonFailed1,
                string.Format(IndexerMessages.DeletionFailedSourceFile, storageId, archiveStorageId));

            return false;
        }

        return true;
    }


    private static IntegrityReportEntry<T> AppendReportEntry<T>(List<IntegrityReportEntry<T>> items, T id)
    {
        IntegrityReportEntry<T>? entry = items.FirstOrDefault(item => EqualityComparer<T>.Default.Equals(item.ID, id));

        if (entry != null)
            return entry;

        entry = new IntegrityReportEntry<T> { ID = id };
        items.Add(entry);
        return entry;
    }


    /// <summary>
    /// Saves the report after the integrity check has been processed.
    /// The save operation is attempted twice.
    /// 
    /// IMPORTANT: If the report cannot be saved, the information is lost forever!
    /// </summary>
    private void GenerateReport()
    {
        string storageId = IndexerStorageService.BuildIntegrityReportStorageId(DateTime.UtcNow);

        if (_report.HasDetectedIssue())
            Console.WriteLine(string.Format(IndexerMessages.ReportedIssues, storageId));
        else
            Console.WriteLine(IndexerMessages.ReportedNoIssue);


        if (!_indexerStorage.SaveJsonReport(_report.Tracer, storageId, _report))
        {
            _report.Tracer.TraceEvent(Severity.Error, IndexerCodes.IntegrityReportFailed,
                string.Format(IndexerMessages.IntegrityReportFailed, storageId));

            // Try 2
            if (!_indexerStorage.SaveJsonReport(_report.Tracer, storageId, _report))
                Console.WriteLine(IndexerMessages.SavingReportFailed);
        }
    }

    public static void WriteOutput(string text)
    {
        Console.WriteLine($"[{DateTime.Now:dd/MM HH:mm:ss}] {text}");
    }
}
