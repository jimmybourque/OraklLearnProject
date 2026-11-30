using JbtiEvolution.OraklLearn.AdminAPI.Models;
using JbtiEvolution.OraklLearn.AdminAPI.Properties;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.AdminAPI.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class UserProfilesController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<AppSettings> appSettings,
        IOptions<IndexerQueueSettings> indexerQueueSettings,
        ILogger<UserProfilesController> logger)
        : ControllerBase(openIdSettings, storageSettings, appSettings)
{
    const string ETAG_HEADER = "ETag";
    const string IF_MATCH_HEADER = "If-Match";

    private readonly AzBlobStorage _tracingStorage = new(new(storageSettings.Value.AccountName,
        storageSettings.Value.TracingContainer, storageSettings.Value.AccountKey));

    private readonly AzBlobStorage _catalogStorage = new(new(storageSettings.Value.AccountName,
        storageSettings.Value.CatalogContainer, storageSettings.Value.AccountKey));

    private readonly AzBlobStorage _bookEditorCachingStorage = new(new(storageSettings.Value.AccountName,
        storageSettings.Value.BookEditorCachingContainer, storageSettings.Value.AccountKey));

    private readonly AzBlobStorage _examEditorCachingStorage = new(new(storageSettings.Value.AccountName,
        storageSettings.Value.ExamEditorCachingContainer, storageSettings.Value.AccountKey));

    private readonly AzBlobStorage _revisionProjectStorage = new(new(storageSettings.Value.AccountName,
        storageSettings.Value.RevisionProjectContainer, storageSettings.Value.AccountKey));

    private readonly IndexerQueueSettings _indexerQueue = indexerQueueSettings.Value;

    [HttpGet]
    public ActionResult<IReadOnlyCollection<AdminUserProfile>> GetAll()
    {
        LogTracer tracer = new();
        List<string> ids = ProfileStorage.GetPrefixedList(tracer, ObjectExtensions.ProfileStorage_UserPrefix);

        if (tracer.HasError)
        {
            var error = tracer.Logs.First(l => l.Severity == Severity.Error);
            Console.Error.WriteLine(error);

            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        var profiles = new AdminUserProfile?[ids.Count];

        ActionResult? errorResult = null;
        object errorLock = new();

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism =
                Math.Min(AppSettings.GetUserProfileMaxConcurrency, Math.Max(1, ids.Count))
        };

        Parallel.For(0, ids.Count, parallelOptions, (index, state) =>
        {
            string id = ids[index];

            if (!CanReadProfile(id, out AdminUserProfile? profile, out IActionResult? result) ||
                profile is null)
            {
                string error = string.Format(AdminApiMessages.FailedLoadingUserProfile, id);

                ActionResult actionResult = result as ActionResult
                    ?? StatusCode(StatusCodes.Status500InternalServerError, error);

                Console.Error.WriteLine(new { error });

                lock (errorLock)
                    errorResult ??= actionResult;

                state.Stop();
                return;
            }

            profiles[index] = profile;
        });

        if (errorResult is not null)
            return errorResult;

        // The profile API is intentionally breaking: blobs without the new
        // tenant/object identity cannot be addressed safely by the Admin UI.
        // Do not expose those legacy records as selectable profiles.
        return Ok(profiles
            .Where(profile => profile is not null &&
                profile.TenantId != Guid.Empty &&
                profile.ObjectId != Guid.Empty)
            .ToArray());
    }

    [HttpGet("{profileId}")]
    public ActionResult<AdminUserProfile> GetById(string profileId)
    {
        if (!TryGetStorageId(profileId, out string storageId))
            return BadRequest(Resources.InvalidTenantObjectIds);

        if (!CanReadProfileWithETag(storageId, out AdminUserProfile? profile, out string? etag, out IActionResult? result) ||
            profile is null)
        {
            string error = string.Format(AdminApiMessages.FailedLoadingUserProfile, profileId);

            ActionResult actionResult = result as ActionResult
                ?? StatusCode(StatusCodes.Status500InternalServerError, error);

            Console.Error.WriteLine(new { error });

            return actionResult;
        }

        if (!string.IsNullOrWhiteSpace(etag))
            Response.Headers[ETAG_HEADER] = etag;

        return Ok(profile);
    }

    [HttpGet("trace/{traceId:guid}.json")]
    public IActionResult GetTraceJson(Guid traceId)
    {
        LogTracer tracer = new();
        string id = $"{traceId}.json".ToLower();
        string json = _tracingStorage.ReadJson(tracer, id);

        if (json == null)
            return NotFound();

        if (tracer.HasError)
        {
            var error = tracer.Logs.First(l => l.Severity == Severity.Error);
            Console.Error.WriteLine(error);

            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        Response.Headers.ContentDisposition = $"inline; filename=\"{traceId}.json\"";
        return Content(FormatJsonForDisplay(json), "text/plain; charset=utf-8");
    }

    [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
    [HttpPost]
    public ActionResult<AdminUserProfile> Create(AdminUserProfile profile)
    {
        LogTracer tracer = new();
        Normalize(profile);

        profile.Events.Add(new UserProfileEvent()
        {
            Date = DateTime.Now,
            ConfirmedDate = DateTime.Now,
            TransactionId = Guid.NewGuid(),
            Message = Resources.EventUserCreated
        });

        var validationErrors = ValidateProfile(profile);
        if (validationErrors.Count > 0)
        {
            return BadRequest(new ValidationProblemDetails(validationErrors));
        }

        string json = JsonTool.From(profile);
        string storageId = GetStorageId(profile);

        ProfileStorage.WriteJson(tracer, storageId, json, overwrite: false);

        if (tracer.HasError)
        {
            var error = tracer.Logs.First(l => l.Severity == Severity.Error);
            Console.Error.WriteLine(new { error });

            // Check if the user already exists
            if (error.Code == AzBlobCodes.AzureBlobStorageBytesWriteException)
                return new ConflictResult();

            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        ETagJsonStorage? createdProfile = ProfileStorage.ReadJsonWithETag(tracer, storageId);
        var dict = new Dictionary<string, string> { ["username"] = profile.UserId };

        if (createdProfile?.Json == null
            || !ProfileStorage.SetMetadata(tracer, storageId, dict, createdProfile.ETag))
        {
            Console.Error.WriteLine(Resources.FailedSetProfileMetadata);
            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        return CreatedAtAction(nameof(GetById), new { profileId = GetStorageKey(profile) }, profile);
    }


    [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
    [HttpPut("{profileId}")]
    public ActionResult<AdminUserProfile> Update(string profileId, AdminUserProfile profile)
    {
        LogTracer tracer = new();
        Normalize(profile);

        var validationErrors = ValidateProfile(profile);
        if (validationErrors.Count > 0)
        {
            return BadRequest(new ValidationProblemDetails(validationErrors));
        }

        string ifMatch = Request.Headers[IF_MATCH_HEADER].ToString();
        if (string.IsNullOrWhiteSpace(ifMatch))
            return StatusCode(StatusCodes.Status428PreconditionRequired, "Missing If-Match header.");

        if (!TryGetStorageId(profileId, out string storageId) || storageId != GetStorageId(profile))
            return BadRequest(Resources.MismatchProfileTenantObjectIds);

        if (!CanReadProfile(storageId, out AdminUserProfile? profile2, out IActionResult? result) ||
            profile2 is null)
        {
            string error = string.Format(AdminApiMessages.FailedLoadingUserProfile, profileId);

            ActionResult actionResult = result as ActionResult
                ?? StatusCode(StatusCodes.Status500InternalServerError, error);

            Console.Error.WriteLine(new { error });

            return actionResult;
        }

        EnsureProfileGraph(profile2);
        UpdateUserIdentification(profile, profile2);
        UpdateAccountActivation(profile, profile2);
        UpdateConfirmedEvents(profile, profile2);
        UpdateRemovedContents(profile, profile2);


        // Updating credit count
        var creditJustificationErrors = ValidateCreditJustification(profile, profile2);
        if (creditJustificationErrors.Count > 0)
            return BadRequest(new ValidationProblemDetails(creditJustificationErrors));

        UpdateRemainingCredits(profile, profile2);
        profile.CreditsJustification = null; // Release the justification after storing it in the event list


        // Save the profile
        string json = JsonTool.From(profile2);
        ETagStorageReference? reference = ProfileStorage.WriteJsonIfMatch(tracer, storageId, json, ifMatch);


        // If the profiles have changed since the client last read them, the ETag will not match
        // and we should return a 412 Precondition Failed response.
        if (tracer.Logs.Any(l => l.Code == AzBlobCodes.TransferringBytesEtagPrecondFailed))
            return StatusCode(StatusCodes.Status412PreconditionFailed, Resources.ProfileHttp412);

        if (tracer.HasError)
        {
            var error = tracer.Logs.First(l => l.Severity == Severity.Error);
            Console.Error.WriteLine(error);

            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        if (!string.IsNullOrWhiteSpace(reference?.ETag))
            Response.Headers[ETAG_HEADER] = reference.ETag;

        return Ok(profile2);
    }

    [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
    [HttpDelete("{profileId}")]
    public async Task<IActionResult> Delete(string profileId, [FromBody] DeleteUserProfileRequest? request)
    {
        if (request?.Acknowledged != true)
            return BadRequest(Resources.UserConfirmationRequired);

        if (!TryGetStorageId(profileId, out string storageId))
            return BadRequest(Resources.InvalidProfileId);

        if (!CanReadProfile(storageId, out AdminUserProfile? profile, out IActionResult? readResult) ||
            profile is null)
        {
            return readResult ?? StatusCode(StatusCodes.Status500InternalServerError);
        }

        EnsureProfileGraph(profile);

        // Deleting an account permanently removes every owned book and exam,
        // whether private or published. Catalog-linked content belongs to another
        // profile and is preserved; only this user's relationship is removed.
        UserContent[] contentToDelete = [.. profile.Collection.Where(content => !content.IsCatalogLinked)];

        try
        {
            await RemoveCatalogLinksAsync(profile, profileId);

            foreach (UserContent content in contentToDelete.Where(content => content.IsPublished))
                await SendUnindexMessageAsync(content, profileId);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, string.Format(Resources.UnableDeletePrivateUserContent, profileId));
            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        LogTracer contentTracer = new();
        foreach (UserContent content in contentToDelete)
            _catalogStorage.DeleteWithPrefix(contentTracer, content.Bid.ToString());

        if (contentTracer.HasError)
        {
            logger.LogError(string.Format(Resources.UnableDeletePrivateUserContent, profileId));
            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        // Editor media/session caches and revision projects are private account
        // data as well. They use the same tenant/object prefix as the profile.
        LogTracer privateDataTracer = new();
        _bookEditorCachingStorage.DeleteWithPrefix(privateDataTracer, profileId);
        _examEditorCachingStorage.DeleteWithPrefix(privateDataTracer, profileId);
        _revisionProjectStorage.DeleteWithPrefix(privateDataTracer, profileId);

        if (privateDataTracer.HasError)
        {
            logger.LogError(string.Format(Resources.UnableDeletePrivateUserContent, profileId));
            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        LogTracer profileTracer = new();
        ProfileStorage.Delete(profileTracer, storageId);

        if (profileTracer.Logs.Any(l => l.Code == AzBlobCodes.AzureBlobStorageBlobNotFound))
            return NotFound();

        if (profileTracer.HasError)
        {
            var error = profileTracer.Logs.First(l => l.Severity == Severity.Error);
            Console.Error.WriteLine(error);

            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        return NoContent();
    }

    private async Task RemoveCatalogLinksAsync(AdminUserProfile profile, string profileId)
    {
        foreach (UserContent content in profile.Collection.Where(content => content.IsCatalogLinked))
        {
            ProfileRelationshipCommandMessage message = new(
                Guid.NewGuid(),
                ToIndexingContentKind(content),
                content.Bid,
                profileId,
                LinkingMode.Linking,
                OperationType.Remove,
                InteractionScope.User);

            await MessageSender.Send(_indexerQueue.ConnectionString, _indexerQueue.QueueName, message);
        }
    }

    private async Task SendUnindexMessageAsync(UserContent content, string profileId)
    {
        IndexingCommandMessage message = new(
            Guid.NewGuid(),
            new IndexingCommandContent(profileId, content.Bid, ToIndexingContentKind(content)),
            IndexationAction.Unindex);

        // The Indexer removes the item from its public index and emits the
        // publishing relationship removal for every profile linked to this content.
        await MessageSender.Send(_indexerQueue.ConnectionString, _indexerQueue.QueueName, message);
    }

    private static IndexingContentKind ToIndexingContentKind(UserContent content) => content.Kind switch
    {
        ContentKinds.Book => IndexingContentKind.Book,
        ContentKinds.Exam => IndexingContentKind.Exam,
        _ => throw new InvalidOperationException($"Unsupported content kind '{content.Kind}'.")
    };

    private static string GetStorageId(AdminUserProfile profile) =>
        new ProfileIdentity(profile.TenantId, profile.ObjectId).StorageId;

    private static string GetStorageKey(AdminUserProfile profile) =>
        new ProfileIdentity(profile.TenantId, profile.ObjectId).StorageKey;

    private static bool TryGetStorageId(string profileId, out string storageId)
    {
        if (ProfileIdentity.TryParseStorageKey(profileId, out ProfileIdentity identity))
        {
            storageId = identity.StorageId;
            return true;
        }

        storageId = string.Empty;
        return false;
    }

    private static string FormatJsonForDisplay(string json)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(json);
            return JsonTool.From(document.RootElement);
        }
        catch (JsonException)
        {
            return json;
        }
    }

    private static void Normalize(AdminUserProfile profile)
    {
        profile.FirstName = profile.FirstName?.Trim() ?? string.Empty;
        profile.LastName = profile.LastName?.Trim() ?? string.Empty;
        profile.UserId = profile.UserId?.Trim() ?? string.Empty;
        EnsureProfileGraph(profile);
        profile.CreditsJustification = string.IsNullOrWhiteSpace(profile.CreditsJustification)
            ? null
            : profile.CreditsJustification.Trim();
    }

    private static void EnsureProfileGraph(AdminUserProfile profile)
    {
        profile.Events ??= [];
        profile.Collection ??= [];
        profile.Finance ??= new FinancialProfile();
    }

    private static Dictionary<string, string[]> ValidateProfile(AdminUserProfile profile)
    {
        var errors = ValidateRequiredText(profile);

        foreach (var error in ValidatePositiveNumbers(profile))
            errors[error.Key] = error.Value;

        return errors;
    }

    private static Dictionary<string, string[]> ValidateRequiredText(AdminUserProfile profile)
    {
        var errors = new Dictionary<string, string[]>();

        if (profile.TenantId == Guid.Empty)
            errors["tenantId"] = ["The tenant ID is required."];

        if (profile.ObjectId == Guid.Empty)
            errors["objectId"] = ["The object ID is required."];

        if (string.IsNullOrWhiteSpace(profile.UserId))
            AddRequiredTextError(errors, "userId");

        if (string.IsNullOrWhiteSpace(profile.FirstName))
            AddRequiredTextError(errors, "firstname");

        if (string.IsNullOrWhiteSpace(profile.LastName))
            AddRequiredTextError(errors, "lastname");

        for (var index = 0; index < profile.Collection.Count; index++)
            if (string.IsNullOrWhiteSpace(profile.Collection[index].Title))
                AddRequiredTextError(errors, $"collection[{index}].title");

        for (var index = 0; index < profile.Events.Count; index++)
            if (string.IsNullOrWhiteSpace(profile.Events[index].Message))
                AddRequiredTextError(errors, $"events[{index}].message");

        return errors;
    }

    private static Dictionary<string, string[]> ValidatePositiveNumbers(AdminUserProfile profile)
    {
        var errors = new Dictionary<string, string[]>();

        if (profile.Finance.Credits < 0)
            AddNonNegativeNumberError(errors, "finance.credits");

        if (profile.Finance.Costing is { } costing)
        {
            foreach (var field in GetCostingValues(costing))
                if (field.Value <= 0)
                    AddPositiveNumberError(errors, $"finance.costing.{field.Name}");
        }

        return errors;
    }

    private static Dictionary<string, string[]> ValidateCreditJustification(AdminUserProfile profile, AdminUserProfile persistedProfile)
    {
        var errors = new Dictionary<string, string[]>();

        if (profile.Finance.Credits == persistedProfile.Finance.Credits)
            return errors;

        int length = profile.CreditsJustification?.Length ?? 0;
        if (length < 10 || length > 120)
            errors["creditsJustification"] = [Resources.InvalidJustificationLength];

        return errors;
    }

    private static IEnumerable<(string Name, decimal Value)> GetCostingValues(CostingProfile costing)
    {
        yield return ("minimum", costing.Minimum);
        yield return ("imageBook", costing.ImageBook);
        yield return ("sectionText", costing.SectionText);
        yield return ("sectionAudio", costing.SectionAudio);
        yield return ("sectionQuiz", costing.SectionQuiz);
        yield return ("chapterImage", costing.ChapterImage);
        yield return ("chapterTextBase", costing.ChapterTextBase);
        yield return ("chapterTextLevel", costing.ChapterTextLevel);
        yield return ("chapterAudioBase", costing.ChapterAudioBase);
        yield return ("chapterAudioLevel", costing.ChapterAudioLevel);
        yield return ("examChapter", costing.ExamChapter);
        yield return ("exam25Questions", costing.Exam25Questions);
        yield return ("finetune", costing.Finetune);
        yield return ("bookStructure", costing.BookStructure);
        yield return ("deepStructure", costing.DeepStructure);
    }

    private static void AddPositiveNumberError(Dictionary<string, string[]> errors, string key)
    {
        errors[key] = [Resources.MustBeGreaterThanZero];
    }

    private static void AddNonNegativeNumberError(Dictionary<string, string[]> errors, string key)
    {
        errors[key] = [Resources.CannotBeNegative];
    }

    private static void AddRequiredTextError(Dictionary<string, string[]> errors, string key)
    {
        errors[key] = [Resources.TextCannotBeEmpty];
    }

    /// <summary>
    /// Add an event for each removed book, exam and revision project by the administrator, to keep track 
    /// of the changes in the user profile
    /// </summary>
    private void UpdateRemovedContents(AdminUserProfile profile, AdminUserProfile profile2)
    {
        foreach (var item2 in profile2.Collection)
        {
            if (!profile.Collection.Any(e => e.Bid == item2.Bid))
            {
                string message = item2.Kind == ContentKinds.Book
                    ? string.Format(Resources.EventRemovedBook, item2.Title, item2.Bid)
                    : string.Format(Resources.EventRemovedExam, item2.Title, item2.Bid);

                profile2.Events.Add(new UserProfileEvent
                {
                    Date = DateTime.UtcNow,
                    Message = message,
                    TransactionId = Guid.NewGuid(),
                    AdminId = GetCurrentIdentityId()
                });
            }
        }
    }

    /// <summary>
    /// Add an event if the administrator has changed the remaining balance.
    /// </summary>
    private void UpdateRemainingCredits(AdminUserProfile profile, AdminUserProfile profile2)
    {
        string justification = profile.CreditsJustification?.Trim() ?? Resources.NotAvailable;

        // Remove the last dot if it exists because the resource text already includes the dot.
        if (justification[^1] == '.')
            justification = justification[..^1];


        bool creditsChanged = profile.Finance.Credits != profile2.Finance.Credits;

        if (profile.Finance.Credits > profile2.Finance.Credits)
        {
            int change = profile.Finance.Credits - profile2.Finance.Credits;
            string plurial = change > 1 ? "s" : "";

            // Credits have been added
            profile2.Events.Add(new UserProfileEvent
            {
                Date = DateTime.UtcNow,
                TransactionId = Guid.NewGuid(),
                AdminId = GetCurrentIdentityId(),
                Message = string.Format(Resources.ProfileCreditAdded, change, plurial, justification),
            });
        }
        else if (profile.Finance.Credits < profile2.Finance.Credits)
        {
            int change = profile2.Finance.Credits - profile.Finance.Credits;
            string plurial = change > 1 ? "s" : "";

            // Credits have been substracted
            profile2.Events.Add(new UserProfileEvent
            {
                Date = DateTime.UtcNow,
                TransactionId = Guid.NewGuid(),
                AdminId = GetCurrentIdentityId(),
                Message = string.Format(Resources.ProfileCreditSubstracted, change, plurial, justification)
            });
        }

        if (creditsChanged)
            profile2.CreditsJustification = profile.CreditsJustification;

        profile2.Finance = profile.Finance; // Must be after the event creation for any credit change
    }

    private static void UpdateConfirmedEvents(AdminUserProfile profile, AdminUserProfile profile2)
    {
        foreach (var item in profile.Events)
        {
            var item2 = profile2.Events.FirstOrDefault(e => e.TransactionId == item.TransactionId);

            if (item2 != null)
                item2.ConfirmedDate = item.ConfirmedDate;
        }
    }

    private void UpdateAccountActivation(AdminUserProfile profile, AdminUserProfile profile2)
    {
        if (profile2.IsEnabled != profile.IsEnabled)
        {
            // The profile activation has changed
            profile2.Events.Add(new UserProfileEvent
            {
                Date = DateTime.UtcNow,
                Message = profile.IsEnabled ? Resources.EventProfileActivated : Resources.EventProfileDisabled,
                TransactionId = Guid.NewGuid(),
                AdminId = GetCurrentIdentityId()
            });
        }

        profile2.IsEnabled = profile.IsEnabled; // Must be after the event creation for the profile activation change
    }
    private void UpdateUserIdentification(AdminUserProfile profile, AdminUserProfile profile2)
    {
        if (profile2.FirstName != profile.FirstName || profile2.LastName != profile.LastName)
        {
            profile2.Events.Add(new UserProfileEvent
            {
                Date = DateTime.UtcNow,
                Message = string.Format(Resources.EventNameChanged,
                    $"{profile2.FirstName} {profile2.LastName}",
                    $"{profile.FirstName} {profile.LastName}"),
                TransactionId = Guid.NewGuid(),
                AdminId = GetCurrentIdentityId()
            });
        }

        profile2.FirstName = profile.FirstName; // Must be after the event creation for any user name change
        profile2.LastName = profile.LastName;
    }
}
