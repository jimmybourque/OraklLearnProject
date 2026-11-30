using Azure.Messaging.ServiceBus;
using JbtiEvolution.BnonAI.API;
using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.Properties;
using JbtiEvolution.OraklLearn.Catalog.Dto.Models;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;
using Microsoft.Identity.Web;
using Microsoft.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    public abstract class ControllerBase : Controller
    {
        private static readonly TimeSpan MessageDispatchTimeout = TimeSpan.FromSeconds(30);
        private readonly ServiceBusDto _serviceBusSettings;
        protected readonly ApiSettingsDto ApiSettings;
        protected readonly AzBlobStorage TracingStorage;
        protected readonly AzBlobStorage ProfileStorage;
        protected readonly StorageSettings StorageSettings;
        protected readonly OpenIdSettings OpenIdSettings;

        public ControllerBase(
            IOptions<OpenIdSettings> openIdSettings,
            IOptions<ApiSettingsDto> apiSettings,
            IOptions<StorageSettings> storageSettings,
            IOptions<ServiceBusDto> serviceBusSettings)
        {
            StorageSettings = storageSettings.Value;

            TracingStorage = new(new(storageSettings.Value.AccountName,
                storageSettings.Value.TracingContainer, storageSettings.Value.AccountKey));

            ProfileStorage = new(new(storageSettings.Value.AccountName,
                storageSettings.Value.ProfileContainer, storageSettings.Value.AccountKey));

            ApiSettings = apiSettings.Value;
            _serviceBusSettings = serviceBusSettings.Value;
            OpenIdSettings = openIdSettings.Value;
        }

        protected bool CanReadUserProfile(string userId,
            out IActionResult? result, out UserProfile? profile, out string? etag)
        {
            profile = null;
            etag = null;

            ETagJsonStorage? reference = ReadOrCreateUserProfile(userId);

            if (reference?.Json == null)
            {
                result = new BadRequestObjectResult(new ResultMessageDto(
                    ApiCodes.UserProfileNotFound, Resources.UserProfileNotFound));
                return false;
            }

            if (!CanDeserialize(reference.Json, out profile, out result) || profile is null)
                return false;

            if (!profile.IsEnabled)
            {
                result = new ForbidResult();
                return false;
            }

            result = null;
            return true;
        }


        protected bool CanWriteUserProfile(ITracable tracer, string userId, UserProfile profile, string etag)
        {
            string json = JsonTool.From(profile);

            ETagStorageReference? reference = ProfileStorage.WriteJsonIfMatch(tracer, ToProfileStorageId(userId), json, etag);
            return !tracer.HasError;
        }

        protected bool CanDeserialize<T>(string json, out T? obj, out IActionResult? result)
        {
            obj = default;
            result = null;

            try
            {
                obj = JsonTool.To<T>(json)!;

                if (obj == null)
                {
                    result = new BadRequestObjectResult(new ResultMessageDto(
                         ApiCodes.CanDeserializeFailed, Resources.CanDeserializeFailed));
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                result = new BadRequestObjectResult(new ResultMessageDto(
                    ApiCodes.CanDeserializeException, Resources.CanDeserializeException));

                return false;
            }
        }

        protected bool CanReadProfileWithETag(string userId, out IActionResult? result, out UserProfile? profile, out string? etag)
        {
            profile = null;
            etag = null;

            var tracer = new LogTracer();

            ETagJsonStorage? readResult = ReadOrCreateUserProfile(userId, tracer);

            if (readResult == null || readResult.Json == null)
            {
                result = new BadRequestObjectResult(new ResultMessageDto(
                    ApiCodes.UserProfileNotFound, Resources.UserProfileNotFound));
                return false;
            }

            if (!CanDeserialize(readResult.Json, out profile, out result) || profile is null)
                return false;

            etag = readResult.ETag;

            if (!profile.IsEnabled)
            {
                result = new ForbidResult();
                return false;
            }

            result = null;
            return true;
        }

        protected IActionResult TryGetStates<T>(Guid t)
            where T : TransactionBase
        {
            const int MaxAttempts = 2;

            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                try
                {
                    return GetStates<T>(t, TracingStorage);
                }
                catch (Azure.RequestFailedException) when (attempt < MaxAttempts)
                {
                    // Retry if there are remaining retry attempts
                }
                catch (Azure.RequestFailedException)
                {
                    return StatusCode(StatusCodes.Status503ServiceUnavailable,
                        new ResultMessageDto(ApiCodes.TryGetStatesFailed, string.Format(Resources.TryGetStatesFailed, t)));
                }
            }

            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ResultMessageDto(ApiCodes.UnknownError1, Resources.UnknownError));
        }

        protected T TryGetStates<T>(Guid t, out IActionResult? actionResult)
            where T : TransactionBase
        {
            const int MaxAttempts = 2;

            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                try
                {
                    return GetStates<T>(t, TracingStorage, out actionResult);
                }
                catch (Azure.RequestFailedException) when (attempt < MaxAttempts)
                {
                    // Retry when the file is replaced while it is being read.
                }
                catch (Azure.RequestFailedException)
                {
                    actionResult = StatusCode(StatusCodes.Status503ServiceUnavailable,
                        new ResultMessageDto(ApiCodes.UnknownError1, Resources.UnknownError));
                    return null!;
                }
            }

            actionResult = StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ResultMessageDto(ApiCodes.UnknownError1, Resources.UnknownError));
            return null!;
        }

        private T GetStates<T>(Guid t, IStorage storage, out IActionResult? actionResult)
            where T : TransactionBase
        {
            if (!HasUserName(out var responseUs, out string? userId))
            {
                actionResult = responseUs;
                return null;
            }

            string? json = storage.ReadJson(new LogTracer(), $"{t}.json");

            if (json == null)
            {
                actionResult = NotFound();
                return null;
            }

            if (!TryDeserialize(json, out T? states))
            {
                actionResult = InvalidStoredJsonDataResult();
                return null;
            }

            if (states!.UserId != userId)
            {
                actionResult = new ForbidResult();
                return null;
            }

            actionResult = null;
            return states;
        }

        private IActionResult GetStates<T>(Guid t, IStorage storage)
            where T : TransactionBase
        {
            if (!HasUserName(out var responseUs, out string? userId))
                return responseUs;

            string? json = storage.ReadJson(new LogTracer(), $"{t}.json");

            if (json == null)
                return NotFound();

            if (!TryDeserialize(json, out T? states))
                return InvalidStoredJsonDataResult();

            if (states!.UserId != userId)
                return new ForbidResult();

            return new OkObjectResult(states);
        }

        protected async Task<IActionResult> PostTransactionAsync<TRANSACTION, MESSAGE>(
            TRANSACTION transaction, MESSAGE message)
            where TRANSACTION : TransactionBase
            where MESSAGE : StructureMessage
        {

            if (!ProfileIdentity.TryParseStorageKey(transaction.UserId, out ProfileIdentity identity))
                return BadRequest(new ResultMessageDto(ApiCodes.ApiPostTask_MissingNameClaim,
                    "The authenticated identity must contain valid tid and oid claims."));

            transaction.Id = Guid.NewGuid();
            transaction.TenantId = identity.TenantId;
            transaction.ObjectId = identity.ObjectId;
            transaction.Created = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            transaction.State = States.Pending;
            transaction.Logs = [Resources.PendingTransactionLogEntry];


            if (!CanCreateTransaction(transaction.Id, transaction, TracingStorage,
                out IActionResult? result, out string? signature))
                return result;

            // Send the command signal to the message queue
            message.TransactionId = transaction.Id;
            message.Created = DateTime.Now;

            // Sign the command to certify the authenticity of the information persisted in storage
            message.HashDat = signature!;
            message.HashAlg = "SHA256";

            ServiceBusClassMapModel? classMap = _serviceBusSettings.ClassMap?
                .Where(map => map.ClassType.Equals(typeof(MESSAGE).FullName))
                .FirstOrDefault();

            ServiceBusQueueModel? queue = _serviceBusSettings.Queues
                     .FirstOrDefault(q => (classMap != null && q.QueueName.Equals(classMap.QueueName))
                                 || (classMap == null && q.IsDefault));

            if (classMap != null && queue == null)
            {
                string error = string.Format(Resources.MissingServiceBusQueueConfiguration, classMap.QueueName);

                Console.Error.WriteLine(error);
                MarkTransactionDispatchFailed(transaction, ApiCodes.MissingServiceBusQueueConfiguration, error);
                return new BadRequestObjectResult(new ResultMessageDto(
                    ApiCodes.NondispatchableTransaction, Resources.NondispatchableTransaction));
            }
            else if (classMap == null && queue == null)
            {
                string error = string.Format(Resources.MissingDefaultServiceBusQueue, typeof(MESSAGE).FullName);

                Console.Error.WriteLine(error);
                MarkTransactionDispatchFailed(transaction, ApiCodes.MissingDefaultServiceBusQueue, error);
                return new BadRequestObjectResult(new ResultMessageDto(
                    ApiCodes.NondispatchableTransaction, Resources.NondispatchableTransaction));
            }

            IActionResult? dispatchResult;
            try
            {
                dispatchResult = await TrySendMessageAsync(queue!.ConnectionString, queue.QueueName, message);

                if (dispatchResult != null)
                {
                    string error = string.Format(Resources.TransactionDispatchFailed, queue.QueueName);

                    Console.Error.WriteLine(error);
                    MarkTransactionDispatchFailed(transaction, ApiCodes.TransactionDispatchFailed, error);
                }
            }
            catch (Exception ex)
            {
                string error = string.Format(Resources.TransactionDispatchException, ex.Message);
                Console.Error.WriteLine(error);

                MarkTransactionDispatchFailed(transaction, ApiCodes.TransactionDispatchException, error);

                dispatchResult = StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new ResultMessageDto(ApiCodes.UnknownError1, Resources.UnknownError));
            }

            if (dispatchResult != null)
                return dispatchResult;

            return Ok(new JobReferenceDto() { TransactionId = transaction.Id });
        }

        private void MarkTransactionDispatchFailed<T>(T transaction, int code, string error)
            where T : TransactionBase
        {
            transaction.State = States.Error;
            transaction.Logs = [.. transaction.Logs ?? [], $"{code} - {error}"];

            try
            {
                string json = JsonTool.From(transaction);
                LogTracer tracer = new();

                IStorageReference? reference = TracingStorage.Write(
                    tracer, transaction.Id.ToString(), Encoding.UTF8.GetBytes(json),
                    "json", "application/json", overwrite: true);

                if (reference == null || tracer.HasError)
                    Console.Error.WriteLine($"Unable to persist failed dispatch state for transaction {transaction.Id}.");
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Unable to persist failed dispatch state for transaction {transaction.Id}: {ex.Message}");
            }
        }

        protected async Task<IActionResult?> TrySendMessageAsync<T>(string connectionString, string queueName, T message)
            where T : StructureMessage
        {
            using CancellationTokenSource dispatchCancellation = CancellationTokenSource.CreateLinkedTokenSource(HttpContext.RequestAborted);
            dispatchCancellation.CancelAfter(MessageDispatchTimeout);

            try
            {
                await MessageSender.Send(connectionString, queueName, message, dispatchCancellation.Token);

                return null;
            }
            catch (OperationCanceledException) when (!HttpContext.RequestAborted.IsCancellationRequested)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new ResultMessageDto(ApiCodes.UnknownError1, Resources.UnknownError));
            }
            catch (ServiceBusException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new ResultMessageDto(ApiCodes.UnknownError1, Resources.UnknownError));
            }
        }

        protected bool CanUpdateUserProfile(string userId, UserProfile profile, string eTag, out IActionResult? result)
        {
            string json = JsonTool.From(profile);

            var tracer = new LogTracer();
            var reference = ProfileStorage.WriteJsonIfMatch(tracer, ToProfileStorageId(userId), json, eTag);

            if (reference == null)
            {
                var error = tracer.Logs.FirstOrDefault(l => l.Severity == Severity.Error);
                Console.WriteLine(error);

                result = new ObjectResult(new ResultMessageDto(ApiCodes.UnknownError1, Resources.UnknownError)) { StatusCode = 500 };
                return false;
            }

            result = null;
            return true;
        }

        /// <summary>
        /// Creation of the book construction transaction.
        /// </summary>
        protected bool CanCreateTransaction<T>(Guid transactionId, T transaction,
            IStorage storage, out IActionResult? result, out string? signature)
        {
            byte[] buffer = Encoding.UTF8.GetBytes(JsonTool.From(transaction));

            // Sign the book generation command
            byte[] sigByt = SHA256.HashData(buffer);
            signature = BitConverter.ToString(sigByt).Replace("-", "").ToLowerInvariant();

            // Record the command
            var tracer = new LogTracer();
            var reference = storage.Write(tracer, transactionId.ToString(), buffer, "json", "application/json", overwrite: true);

            if (reference == null)
            {
                var error = tracer.Logs.FirstOrDefault(l => l.Severity == Severity.Error);

                result = new ObjectResult(new ResultMessageDto(ApiCodes.UnknownError2, Resources.UnknownError)) { StatusCode = 500 };
                return false;
            }

            result = null;
            return true;
        }

        /// <summary>
        /// Ensure that the authenticated session provides the user code.
        /// </summary>
        protected bool HasUserName(out BadRequestObjectResult? response, out string? identityId)
        {
            // Entra emits the compact OIDC claim names in tokens, but the ASP.NET
            // handler can map them to these URI claim types before the identity is
            // persisted in the authentication cookie. Accept both representations
            // so the profile ID is stable for cookie and bearer authentication.
            string? tenantId = HttpContext.User.FindFirstValue(OpenIdSettings.TenantIdClaim);
            string? objectId = HttpContext.User.FindFirstValue(OpenIdSettings.UserObjectIdClaim);

            if (!ProfileIdentity.TryCreate(tenantId, objectId, out ProfileIdentity identity))
            {
                response = BadRequest(new ResultMessageDto(
                    ApiCodes.ApiPostTask_MissingNameClaim,
                    "The authenticated identity must contain valid tid and oid claims."));
                identityId = null;
                return false;
            }

            identityId = identity.StorageKey;
            response = null;
            return true;
        }

        private string? FindClaimValue(params string[] claimTypes) =>
            claimTypes.Select(claimType => HttpContext.User.FindFirst(claimType)?.Value)
                .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

        private static string ToProfileStorageId(string profileKey)
        {
            if (!ProfileIdentity.TryParseStorageKey(profileKey, out ProfileIdentity identity))
                throw new ArgumentException(Resources.InvalidIdentityIdTenantObject, nameof(profileKey));

            return identity.StorageId;
        }

        private ETagJsonStorage? ReadOrCreateUserProfile(string profileKey, ITracable? tracer = null)
        {
            tracer ??= new LogTracer();
            string storageId = ToProfileStorageId(profileKey);
            ETagJsonStorage? reference = ProfileStorage.ReadJsonWithETag(tracer, storageId);
            if (reference?.Json != null)
                return reference;

            if (!ProfileIdentity.TryParseStorageKey(profileKey, out ProfileIdentity identity))
                return null;

            string userName = HttpContext.User.FindFirst(OpenIdSettings.UserIdentityIdClaim)?.Value ?? profileKey;
            string lastname = HttpContext.User.FindFirst(OpenIdSettings.LastNameClaim)?.Value ?? "?";
            string firstname = HttpContext.User.FindFirst(OpenIdSettings.FirstNameClaim)?.Value ?? "?";

            UserProfile profile = new()
            {
                TenantId = identity.TenantId,
                ObjectId = identity.ObjectId,
                UserId = userName,
                FirstName = firstname,
                LastName = lastname,
                IsEnabled = true,
                Finance = new FinancialProfile { Credits = 0 },
                Collection = [],
                Events = []
            };

            string json = JsonTool.From(profile);
            IStorageReference? created = ProfileStorage.WriteJson(tracer, storageId, json, overwrite: false);

            // A concurrent first request may have won the create operation. In
            // either case, read the canonical blob and use the persisted result.
            reference = ProfileStorage.ReadJsonWithETag(tracer, storageId);
            if (reference?.Json == null)
                return null;

            if (created is not null)
            {
                // SetMetadata replaces the blob metadata, so guard it with the
                // ETag obtained after the conditional create.
                reference = ProfileStorage.ReadJsonWithETag(tracer, storageId);
                if (reference?.Json == null)
                    return null;

                var dict = new Dictionary<string, string> { ["username"] = userName };

                if (!ProfileStorage.SetMetadata(tracer, storageId, dict, reference.ETag))
                    return null;

                reference = ProfileStorage.ReadJsonWithETag(tracer, storageId);
            }

            return reference;
        }

        protected bool CanLanguageValid(string language, out IActionResult? response)
        {
            if (!BookSettings.IsValidLanguage(language))
            {
                response = BadRequest(new ResultMessageDto(
                    ApiCodes.ApiPostTask_UnsupportedLanguageCode, Resources.ApiPostTask_UnsupportedLanguageCode));
                return false;
            }

            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(language);

            response = null;
            return true;
        }

        /// <summary>
        /// The remote user must have the exam included in their collection.  
        /// </summary>
        protected bool IsAuthorizedExamAccess(Guid transactionId, string? userId, UserProfile profile, out IActionResult result)
        {
            if (!profile.Collection.Any(item => item.Kind == ContentKinds.Exam && item.Bid == transactionId))
            {
                result = new UnauthorizedResult();
                return false;
            }

            result = Ok();
            return true;
        }

        /// <summary>
        /// The remote user must have the exam included in their collection.  
        /// </summary>
        protected bool IsAuthorizedBookAccess(Guid transactionId, string? userId, UserProfile profile, out IActionResult result)
        {
            if (!profile.Collection.Any(item => item.Kind == ContentKinds.Book && item.Bid == transactionId))
            {
                result = new UnauthorizedResult();
                return false;
            }

            result = Ok();
            return true;
        }


        /// <summary>
        /// Images and audio files are private.
        /// A Signed Access Signature URL is generated for all book content.
        /// </summary>
        protected static void CanCreateSas(IStorage storage, Book book)
        {
            try
            {
                LogTracer tracer = new();

                if (book.AudioUri?.Uri != null)
                    book.AudioUri.Uri =
                        storage.GetUrl(tracer, book.AudioUri.Uri)
                        ?? throw new Exception("book.audioUri");

                if (book.ImageUri?.Uri != null)
                    book.ImageUri.Uri =
                        storage.GetUrl(tracer, book.ImageUri.Uri)
                        ?? throw new Exception("book.imageUri");

                foreach (var section in book.Sections)
                    foreach (var chapter in section.Chapters)
                    {
                        if (chapter.AudioUri?.Uri != null)
                            chapter.AudioUri.Uri =
                                storage.GetUrl(tracer, chapter.AudioUri!.Uri)
                                ?? throw new Exception("book.chapter.audioUri");

                        if (chapter.AudioSynchronizationUri?.Uri != null)
                            chapter.AudioSynchronizationUri.Uri =
                                storage.GetUrl(tracer, chapter.AudioSynchronizationUri.Uri)
                                ?? throw new Exception("book.chapter.audioSynchronizationUri");

                        if (chapter.ImageUri?.Uri != null)
                            chapter.ImageUri.Uri =
                                storage.GetUrl(tracer, chapter.ImageUri!.Uri)
                                ?? throw new Exception("book.chapter.imageUri");
                    }
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to generate SAS for the book content", ex);
            }
        }

        /// <summary>
        /// Try to load the book from the storage.
        /// </summary>
        protected bool CanReadBook(Guid bid, out Book? book, IStorage storage, out IActionResult? result)
        {
            book = null;

            LogTracer tracer = new();
            string json = storage.ReadJson(tracer, $"{bid}.{ObjectExtensions.InitialMarkdown}");

            if (json == null || tracer.Logs.Any(t => t.Code == AzBlobCodes.AzureBlobStorageBookReadException))
            {
                result = new NotFoundResult();
                return false;
            }

            try
            {
                if (!TryDeserialize(json, out book))
                {
                    result = InvalidStoredJsonDataResult();
                    return false;
                }

                result = null;
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to deserialize the book {typeof(Book).Name}", ex);
            }
        }

        /// <summary>
        /// Try to load the exam-data from the storage
        /// </summary>
        protected bool CanReadExam(Guid eid, out Exam? exam, IStorage storage, out IActionResult? result)
        {
            exam = null;

            LogTracer tracer = new();
            string json = storage.ReadJson(tracer, $"{eid.ToString().ToLower()}.{ObjectExtensions.ExamJson}");

            if (json == null || tracer.Logs.Any(t => t.Code == AzBlobCodes.AzureBlobStorageReadException))
            {
                result = new NotFoundResult();
                return false;
            }

            try
            {
                if (!TryDeserialize(json, out exam))
                {
                    result = InvalidStoredJsonDataResult();
                    return false;
                }

                result = null;
                return true;
            }
            catch (Exception ex)
            {
                throw new Exception("Failed to deserialize the exam", ex);
            }
        }

        protected static bool TryDeserialize<T>(string json, out T? value)
        {
            try
            {
                value = JsonTool.To<T>(json);
                return value is not null;
            }
            catch (JsonException)
            {
                value = default;
                return false;
            }
            catch (NotSupportedException)
            {
                value = default;
                return false;
            }
        }

        protected IActionResult InvalidStoredJsonDataResult() =>
            new ObjectResult(new ResultMessageDto(ApiCodes.InvalidStoredJsonDataResult, Resources.InvalidStoredJsonDataResult))
            {
                StatusCode = StatusCodes.Status500InternalServerError
            };

        protected async Task<IActionResult> ProxyPost<ResponseT>(SearchRequest request, HttpClient client,
            ITokenAcquisition tokenAcquisition, string requestUri, string[] scopes, string language)
        {
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;

            // Down stream API call to the catalog service
            string accessToken = await GetCatalogAccessToken(tokenAcquisition, scopes);

            // Request
            using HttpRequestMessage httpRequest = new(HttpMethod.Post, requestUri)
            {
                Content = JsonContent.Create(request)
            };

            httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            httpRequest.Headers.TryAddWithoutValidation("language", language);
            CopyHeader(HeaderNames.AcceptLanguage, httpRequest);

            // Response
            using HttpResponseMessage response = await client.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead);
            string json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode
                || !CanDeserialize(json, out ResponseT? obj, out IActionResult? result))
                return StatusCode((int)response.StatusCode, json);

            return Ok(obj);
        }

        private void CopyHeader(string headerName, HttpRequestMessage request)
        {
            if (Request.Headers.TryGetValue(headerName, out Microsoft.Extensions.Primitives.StringValues value))
            {
                request.Headers.TryAddWithoutValidation(headerName, value.ToArray());
            }
        }

        private async Task<string> GetCatalogAccessToken(ITokenAcquisition tokenAcquisition, string[] scopes)
        {
            ILogger<ControllerBase> logger = HttpContext.RequestServices.GetRequiredService<ILogger<ControllerBase>>();

            try
            {
                return await tokenAcquisition.GetAccessTokenForUserAsync(scopes, user: User);
            }
            catch (MsalUiRequiredException ex)
            {
                // Keep the original exception flow so AuthorizeForScopes can still trigger the required OIDC challenge.
                logger.LogWarning(
                    ex,
                    "Catalog downstream token acquisition requires user interaction. Host={Host}; Scheme={Scheme}; Path={Path}; Scopes={Scopes}; ErrorCode={ErrorCode}; Classification={Classification}; ClaimsPresent={ClaimsPresent}",
                    Request.Host.Value,
                    Request.Scheme,
                    Request.Path.Value,
                    string.Join(' ', scopes),
                    ex.ErrorCode,
                    ex.Classification,
                    !string.IsNullOrWhiteSpace(ex.Claims));
                throw;
            }
            catch (Exception ex)
            {
                // Log enough request context to diagnose cache, consent, or redirect-uri issues without hiding the failure.
                logger.LogError(
                    ex,
                    "Catalog downstream token acquisition failed. Host={Host}; Scheme={Scheme}; Path={Path}; Scopes={Scopes}",
                    Request.Host.Value,
                    Request.Scheme,
                    Request.Path.Value,
                    string.Join(' ', scopes));
                throw;
            }
        }
    }
}
