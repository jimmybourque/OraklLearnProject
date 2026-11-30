using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;

namespace JbtiEvolution.OraklLearn.Indexer.Services;

public sealed class ProfileStorageService(IStorage storage)
{
    private readonly IStorage _storage = storage;

    public static string ToStorageId(string userId)
    {
        if (!ProfileIdentity.TryParseStorageKey(userId, out ProfileIdentity identity))
            throw new ArgumentException("Profile identity must be a valid tenantId-objectId key.", nameof(userId));

        return identity.StorageId;
    }

    public static void AddEvent(UserProfile profile, Guid contentId, string message)
    {
        profile.Events.Add(new UserProfileEvent()
        {
            Date = DateTime.Now,
            TraceId = Guid.NewGuid(),
            TransactionId = contentId,
            Message = message
        });
    }

    public List<string> ListProfileStorageIds(ITracable tracer)
        => _storage.GetPrefixedList(tracer, $"{ObjectExtensions.ProfileStorage_UserPrefix}/") ?? [];

    public List<UserProfile> LoadProfileList(LogTracer tracer)
    {
        List<UserProfile> profiles = [];

        foreach (string storageId in ListProfileStorageIds(tracer))
        {
            if (!TryLoadUserProfileByStorageId(storageId, tracer, out UserProfile? profile, out _))
            {
                tracer.TraceEvent(Severity.Error, IndexerCodes.UserProfileLoadingFailed,
                    string.Format(IndexerMessages.UserProfileLoadingFailed, storageId));
                continue;
            }

            profiles.Add(profile);
        }

        return profiles;
    }

    public bool TryLoadUserProfile(string userId, ITracable tracer, out UserProfile? profile, out string? eTag)
        => TryLoadUserProfileByStorageId(ToStorageId(userId), tracer, out profile, out eTag);

    public bool TryLoadUserProfileByStorageId(string storageId, ITracable tracer, out UserProfile? profile, out string? eTag)
    {
        profile = null;
        eTag = null;

        ETagJsonStorage? data = _storage.ReadJsonWithETag(tracer, storageId);

        if (data == null)
        {
            tracer.TraceEvent(Severity.Error, IndexerCodes.UserProfileNotExists,
               string.Format(IndexerMessages.UserProfileNotExists, storageId));
            return false;
        }

        profile = JsonTool.To<UserProfile>(data.Json);
        eTag = data.ETag;
        return profile != null;
    }

    public bool UpdateUserProfile(string username, string eTag, UserProfile profile, ITracable tracer)
        => UpdateUserProfileByStorageId(ToStorageId(username), eTag, profile, tracer);

    public bool UpdateUserProfileByStorageId(string storageId, string eTag, UserProfile profile, ITracable tracer)
    {
        string json = JsonTool.From(profile);

        if (string.IsNullOrWhiteSpace(json))
        {
            tracer.TraceEvent(Severity.Error, IndexerCodes.UserProfileSerializationError,
                string.Format(IndexerMessages.UserProfileSerializationError, storageId));
            return false;
        }

        ETagStorageReference? reference = _storage.WriteJsonIfMatch(tracer, storageId, json, eTag);

        if (reference == null)
        {
            tracer.TraceEvent(Severity.Error, IndexerCodes.UserProfileUpdateFailed1,
                string.Format(IndexerMessages.UserProfileUpdateFailed, storageId));
            return false;
        }

        return !tracer.HasError;
    }
}
