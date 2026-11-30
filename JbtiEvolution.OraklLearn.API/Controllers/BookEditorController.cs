using JbtiEvolution.BnonAI.API;
using JbtiEvolution.OraklLearn.API.Extensions;
using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.Properties;
using JbtiEvolution.OraklLearn.API.Services;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob.Models;
using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Security.Configuration;
using JbtiEvolution.OraklLearn.Security.Networking;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using JbtiEvolution.OraklLearn.Types.Transactions;
using JbtiEvolution.OraklLearn.Types.Validading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The BookEditor API allows users to review and edit a generated book.")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class BookEditorController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<ApiSettingsDto> apiSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<ServiceBusDto> serviceBusSettings,
        IOptions<ModelPolicies> modelPolicies,
        IOptions<ImageDownloaderSettings> imageDownloaderSettings)
#pragma warning disable CS9107 // Parameter is captured into the state of the enclosing type and its value is also passed to the base constructor. The value might be captured by the base class as well.
        : ControllerBase(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
#pragma warning restore CS9107 // Parameter is captured into the state of the enclosing type and its value is also passed to the base constructor. The value might be captured by the base class as well.
    {
        private const string USER_SESSION_FILE = "usersession.json";

        private readonly ModelPolicies _modelPolicies = modelPolicies.Value;
        private readonly ImageDownloaderSettings _imageDownloaderSettings = imageDownloaderSettings.Value;

        private class ETagData
        {
            public string ETag { get; set; }
            public object Data { get; set; }
            public List<ETagData> InnerData { get; set; } = [];
        }

        private readonly AzBlobStorage _catalogStorage = new(new(storageSettings.Value.AccountName,
            storageSettings.Value.CatalogContainer, storageSettings.Value.AccountKey))
        {
            ExpiryMinutes = apiSettings.Value.BookContentSasMinutes
        };

        private readonly ModelPoliciesBookSettings _bookPolicies =
            modelPolicies.Value.Book ?? throw new ArgumentException("ModelPolicies.Value.Book");

        private readonly AzBlobStorage _cachingStorage = new(new(storageSettings.Value.AccountName,
            storageSettings.Value.BookEditorCachingContainer, storageSettings.Value.AccountKey));


        [HttpGet("books")]
        [SwaggerOperation("Return the user's collection of books.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains and invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The information about the collection of books.", typeof(CollectionResponse))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(BookCollectionResponseExample))]
        [Produces("application/json")]
        public IActionResult GetBooks(
            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            profile!.Collection = profile!.Collection.Where(book => book.Kind == ContentKinds.Book).Reverse().ToList();

            CollectionResponse response = new()
            {
                Items = [.. profile!.Collection]
            };

            return new OkObjectResult(response);
        }


        [HttpGet("book/{bid}")]
        [SwaggerOperation("Get the book definition in a Markdown structure.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or the BID contain and invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled or does not have access to the book.")]
        [SwaggerResponse(HttpCodes.FailedDependency, "When a storage failure occurs during processing.")]
        [SwaggerResponse(HttpCodes.OK, "The content definition of the book.", typeof(BookEditorDto))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(BookEditorDtoExample))]
        [Produces("application/json")]
        public async Task<IActionResult> GetBook(
            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid bid,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? userProfile, out _)) return responsePr;
            if (!IsAuthorizedBookAccess(bid, userId, userProfile!, out IActionResult? responseAu)) return responseAu;
            if (!CanReadBook(bid, out Book? book, _catalogStorage, out IActionResult? responseEx)) return responseEx;

            // Editing audio is not supported yet.
            book!.AudioUri = null;
            book.Sections?.ForEach(section => section.Chapters?.ForEach(chapter =>
            {
                chapter.AudioUri = null;
                chapter.AudioSynchronizationUri = null;
            }));

            // Clear existing user-cache content
            _cachingStorage.DeleteWithPrefix(new LogTracer(), userId!);

            // Copy all media file to the user-cache
            if (!await CopyMediaToCache(bid, userId!, book))
                return StatusCode(HttpCodes.FailedDependency);

            // Generate a BookEditor object with a SAS URL to access multimedia files from the cache.
            ITracable tracer = new LogTracer();

            BookEditorDto response = new()
            {
                Bid = bid,
                Date = book!.Created,
                UserId = userId,
                Title = book.Title!,
                Language = book.Language,
                Version = book.Version,
                Sections = [.. book.Sections.Select(section => new BookEditorSectionDto()
                {
                    ETag = GenerateETag(JsonTool.From(section)),
                    Index = section.Index,
                    Title = section.Title,
                    Chapters = [.. section.Chapters.Select(chapter => new BookEditorChapterDto()
                    {
                        ETag = GenerateETag(JsonTool.From(chapter)),
                        Index = chapter.Index,
                        Title = chapter.Title,
                        Content = chapter.Content,
                        ExternalReferences = chapter.ExternalReferences,

                        ImageId = SanitizeUserIdFromImageId(chapter.ImageUri?.Uri),
                        ImageUrl = chapter.ImageUri?.Uri == null ? null
                            : _cachingStorage.GetUrl(tracer, chapter.ImageUri!.Uri)
                    })],
                    Quiz = JsonTool.Copy<QuizDto, Quiz?>(section.Quiz)
                })],
                Summary = book.Summary,
                Tags = book.Tags,

                ImageId = SanitizeUserIdFromImageId(book.ImageUri?.Uri),
                ImageUrl = book.ImageUri?.Uri == null ? null
                    : _cachingStorage.GetUrl(tracer, book.ImageUri!.Uri)
            };

            return new OkObjectResult(response);
        }


        /// <param name="request">The updated book by the user.</param>
        [HttpPost("book")]
        [SwaggerOperation("Update the book definition in a Markdown structure.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or the BID contain and invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled or does not have access to the book.")]
        [SwaggerResponse(HttpCodes.OK, "The book has been updated")]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerRequestExample(typeof(BookEditorDto), typeof(BookEditorDtoExample))]
        [Produces("application/json")]
        public async Task<IActionResult> PostBook(
            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language,

            [SwaggerParameter(Required =true)]
            [FromBody]
            BookEditorDto request)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? userProfile, out _)) return responsePr;
            if (!IsAuthorizedBookAccess(request.Bid, userId, userProfile!, out IActionResult? responseAu)) return responseAu;
            if (!CanReadBook(request.Bid, out Book? originalBook, _catalogStorage, out IActionResult? responseEx)) return responseEx;

            Book? newBook = CloneAndMergeValues(request, originalBook!);

            if (newBook is null)
                return BadRequest(Resources.MissingSectionFromBookSettings);

            // Validate the book policies
            List<ValidationError> errors = [];

            newBook.Valid(_bookPolicies)
                .Where(error => error.Code != TypesCodes.Model_BookRelatedContentLengthPolicy
                    && error.Code != TypesCodes.Model_BookRelatedCountContentPolicy)
                .ToList()
                .ForEach(msg => errors.Add(new ValidationError() { Message = msg.Message!, IsFatal = true }));

            if (request.Version != newBook!.Version)
                errors.Add(new ValidationError() { Message = Resources.BookDataVersionDoNotMatch, IsFatal = true });

            if (errors.Count == 0)
            {
                Book original = originalBook!;
                bool wasPublished = userProfile!.Collection
                    .FirstOrDefault(item => item.Kind == ContentKinds.Book && item.Bid == original.Bid)?
                    .IsPublished == true;

                if (!new ContentRevisionStore(_catalogStorage).TryCreate(
                    "book",
                    original.Bid,
                    original.Version,
                    original.Title ?? string.Empty,
                    userId!,
                    wasPublished,
                    ContentRevisionReason.Save,
                    null,
                    original))
                    return StatusCode(StatusCodes.Status503ServiceUnavailable);

                // Image files uploaded by the editor live in the user's cache.
                // Promote them only after validation succeeds and before the
                // book JSON is written; otherwise the next GET /book reloads
                // the previous catalog image.
                if (!await PersistEditedImagesAsync(request, newBook, userId!))
                    return StatusCode(StatusCodes.Status503ServiceUnavailable);

                newBook.Version++;

                if (!CanWriteBook(newBook, out IActionResult? responseSave))
                    return responseSave;

                return Ok();
            }

            return new BadRequestObjectResult(errors[0]);
        }

        private async Task<bool> PersistEditedImagesAsync(BookEditorDto request, Book book, string userId)
        {
            (bool bookImageSaved, StorageUri? bookImage) = await PersistCachedImageAsync(request.ImageId, userId, book.Bid, "BK0000");

            if (!bookImageSaved)
                return false;

            book.ImageUri = bookImage;

            for (int sectionIndex = 0; sectionIndex < (request.Sections?.Count ?? 0); sectionIndex++)
            {
                BookEditorSectionDto requestedSection = request.Sections![sectionIndex];
                Section? targetSection = book.Sections.ElementAtOrDefault(sectionIndex);

                if (targetSection?.Chapters == null)
                    return false;

                for (int chapterIndex = 0; chapterIndex < (requestedSection.Chapters?.Count ?? 0); chapterIndex++)
                {
                    BookEditorChapterDto requestedChapter = requestedSection.Chapters![chapterIndex];
                    Chapter? targetChapter = targetSection.Chapters.ElementAtOrDefault(chapterIndex);

                    if (targetChapter == null)
                        return false;

                    (bool chapterImageSaved, StorageUri? chapterImage) = await PersistCachedImageAsync(requestedChapter.ImageId, userId, book.Bid, targetChapter.TaskId);
                    if (!chapterImageSaved)
                        return false;

                    targetChapter.ImageUri = chapterImage;
                }
            }

            return true;
        }

        private async Task<(bool Success, StorageUri? ImageUri)> PersistCachedImageAsync(string? imageId, string userId, Guid bid, string taskId)
        {
            // A null ID means that the editor removed the image.
            if (string.IsNullOrWhiteSpace(imageId))
                return (true, null);

            if (imageId.Contains('/') ||
                !imageId.EndsWith($".{ObjectExtensions.CachedJpeg}", StringComparison.OrdinalIgnoreCase))
                return (false, null);

            var tracer = new LogTracer();
            using Stream source = _cachingStorage.ReadStream(tracer, $"{userId}/{imageId}");

            if (source == null || tracer.Logs.Any(log => log.Severity == Severity.Error))
                return (false, null);

            IStorageReference? reference = _catalogStorage.WriteStream(tracer, bid.ToString(), source,
                $"{taskId.ToLowerInvariant()}.{ObjectExtensions.ReleasedJpeg}", "image/jpeg", overwrite: true);

            if (reference == null || string.IsNullOrWhiteSpace(reference.Id))
                return (false, null);

            return (true, new StorageUri(reference.Id, StorageScopes.Public));
        }

        [HttpPost("cache/image/upload")]
        [Consumes("image/jpeg", "image/png", "image/gif", "image/bmp", "image/webp")]
        [SwaggerOperation("Upload a cached JPEG image through the API.")]
        public async Task<IActionResult> UploadCachedImage(
            [FromQuery(Name = "sectionIndex")] string? sectionIndex,
            [FromQuery(Name = "chapterIndex")] string? chapterIndex,

            CancellationToken cancellationToken)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;

            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? userProfile, out _)) return responsePr;
            if (!CanReadCacheWithETag(userId, out BookEditorDto? cache, out string? cacheETag, out IActionResult? responseCa)) return responseCa;
            if (!IsAuthorizedBookAccess(cache!.Bid, userId, userProfile!, out IActionResult? responseAu)) return responseAu;
            if (!CanReadBook(cache.Bid, out Book? book, _catalogStorage, out IActionResult? responseEx)) return responseEx;

            string? existingImageId = null;
            BookEditorChapterDto? targetChapter = null;
            if (string.IsNullOrWhiteSpace(sectionIndex) && string.IsNullOrWhiteSpace(chapterIndex))
            {
                existingImageId = cache.ImageId;
            }
            else if (!string.IsNullOrWhiteSpace(sectionIndex) && !string.IsNullOrWhiteSpace(chapterIndex) &&
                     int.TryParse(sectionIndex, out int sectionNumber) && int.TryParse(chapterIndex, out int chapterNumber))
            {
                targetChapter = cache.Sections?.ElementAtOrDefault(sectionNumber)?.Chapters?.ElementAtOrDefault(chapterNumber);

                if (targetChapter == null)
                    return BadRequest();

                existingImageId = targetChapter.ImageId;
            }
            else
            {
                return BadRequest();
            }

            string imageId = string.IsNullOrWhiteSpace(existingImageId)
                ? SanitizeUserIdFromImageId(GetCachedImageId(cache.Bid, userId))
                : existingImageId!;

            if (imageId.Contains('/') ||
                !imageId.EndsWith($".{ObjectExtensions.CachedJpeg}", StringComparison.OrdinalIgnoreCase))
                return BadRequest();

            if (string.IsNullOrWhiteSpace(Request.ContentType) ||
                !Request.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
                return BadRequest();

            long maxBytes = _imageDownloaderSettings.MaxImageBytes;
            double maxImageSizeMb = Math.Round(maxBytes / (1024d * 1024d), 2);

            if (Request.ContentLength > maxBytes)
                return StatusCode(StatusCodes.Status413RequestEntityTooLarge, new { maxImageSizeMb });

            using MemoryStream image = new();
            byte[] buffer = new byte[81920];
            int read;

            while ((read = await Request.Body.ReadAsync(buffer.AsMemory(), cancellationToken)) > 0)
            {
                if (image.Length + read > maxBytes)
                    return StatusCode(StatusCodes.Status413RequestEntityTooLarge, new { maxImageSizeMb });

                await image.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }

            byte[] imageBytes = image.ToArray();
            try
            {
                NetworkImageSecurity.ValidateRasterImage(imageBytes);
            }
            catch (InvalidDataException)
            {
                return BadRequest(new { error = Resources.UploadedFileIsNotImage });
            }

            image.Position = 0;

            string baseName = $"{userId}/{imageId[..^(ObjectExtensions.CachedJpeg.Length + 1)]}";
            var tracer = new LogTracer();

            IStorageReference? reference = _cachingStorage.WriteStream(
                tracer, baseName, image, ObjectExtensions.CachedJpeg, "image/jpeg", overwrite: true);

            if (reference == null)
                return StatusCode(StatusCodes.Status503ServiceUnavailable);

            string? imageUrl = _cachingStorage.GetUrl(tracer, $"{userId}/{imageId}");
            if (string.IsNullOrWhiteSpace(imageUrl))
                return StatusCode(StatusCodes.Status503ServiceUnavailable);

            // Persist the image reference together with the blob.  The browser
            // also saves the full editor model, but updating the server cache
            // here makes the upload durable before the response is returned.
            // The imageId is exactly the filename written above.
            if (targetChapter == null)
            {
                cache.ImageId = imageId;
                cache.ImageUrl = imageUrl;
            }
            else
            {
                targetChapter.ImageId = imageId;
                targetChapter.ImageUrl = imageUrl;
            }

            string cacheJson = JsonTool.From(cache);
            ETagStorageReference? cacheReference = _cachingStorage.WriteJsonIfMatch(
                tracer, $"{userId}/{USER_SESSION_FILE}", cacheJson, cacheETag!);

            if (cacheReference == null || tracer.Logs.Any(log => log.Severity == Severity.Error))
                return StatusCode(StatusCodes.Status503ServiceUnavailable);

            return Ok(new { imageId, imageUrl });
        }


        [HttpDelete("cache/image/{imageid}")]
        [SwaggerOperation("Clear the cached image associated with the chapter.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or request is not properly structured.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled or subject to any other restriction.")]
        [SwaggerResponse(HttpCodes.OK, "The cached image has been cleared.")]
        [SwaggerResponse(HttpCodes.NotFound, "This chapter do not have a cached image.")]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public IActionResult DeleteCachedImage(
            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language,

            [SwaggerParameter(Required = true)]
            [FromRoute(Name = "imageid")]
            string imageId)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? userProfile, out _)) return responsePr;

            var tracer = new LogTracer();

            string imageName = $"{userId}/{imageId}".ToLower();
            _cachingStorage.Delete(tracer, imageName);

            if (tracer.Logs.Any(l => l.Code == AzBlobCodes.AzureBlobStorageBlobNotFound))
                return NotFound();

            return Ok();
        }

        /// <param name="request">The book content.</param>
        [HttpPost, Route("cache")]
        [SwaggerOperation("Persists the user-data from the book editor into the profile storage. That prevents to lose a work in progress.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or settings contain invalid values.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The book has been successfully cached.")]
        [SwaggerRequestExample(typeof(BookEditorDto), typeof(BookEditorDtoExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public IActionResult SetCache(
            [SwaggerParameter(Required = true)]
            [FromBody]
            BookEditorDto request,

            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out _, out _)) return responsePr;


            request.UserId = userId;
            request.Date = DateTime.Now;

            string json = JsonTool.From(request);
            var tracer = new LogTracer();
            _cachingStorage.WriteJson(tracer, $"{userId}/{USER_SESSION_FILE}", json, overwrite: true);

            if (tracer.Logs.Any(l => l.Severity == Severity.Error))
            {
                Console.Error.WriteLine(JsonTool.From(tracer.Logs));

                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new ResultMessageDto(ApiCodes.BookSetCacheFailed, Resources.BookSetCacheFailed));
            }

            return Ok();
        }


        [HttpGet, Route("cache")]
        [SwaggerOperation("Reads the persisted user-data for the book editor from the profile storage.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The book definition retrieved from the cache.", typeof(BookEditorDto))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(BookEditorDtoExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public IActionResult GetCache(
            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? userProfile, out _)) return responsePr;
            if (!CanReadCache(userId, out BookEditorDto? cache, out IActionResult? responseCa)) return responseCa;

            var tracer = new LogTracer();

            // > Overwrite with valid SAS URLs
            if (!string.IsNullOrWhiteSpace(cache!.ImageId))
                cache.ImageUrl = _cachingStorage.GetUrl(tracer, $"{userId}/{cache.ImageId}");

            cache.Sections?.ForEach(section => section.Chapters?.ForEach(chapter =>
            {
                if (chapter.ImageId != null)
                    chapter.ImageUrl = _cachingStorage.GetUrl(tracer, $"{userId}/{chapter.ImageId}");
            }));

            return Ok(cache);
        }

        private bool CanReadCache(string? userId, out BookEditorDto? cache, out IActionResult? result)
        {
            cache = null;
            result = null;
            var tracer = new LogTracer();

            string json = _cachingStorage.ReadJson(tracer, $"{userId}/{USER_SESSION_FILE}");

            if (json == null)
            {
                result = NotFound();
                return false;
            }

            if (tracer.Logs.Any(l => l.Code == AzBlobCodes.AzureBlobStorageReadException))
            {
                result = NotFound();
                return false;
            }

            if (tracer.Logs.Any(l => l.Severity == Severity.Error))
            {
                Console.Error.WriteLine(JsonTool.From(tracer.Logs));

                result = StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new ResultMessageDto(ApiCodes.BookCanReadCacheFailed, Resources.BookCanReadCacheFailed));
                return false;
            }

            if (!TryDeserialize(json, out cache))
            {
                result = InvalidStoredJsonDataResult();
                return false;
            }

            return true;
        }

        private bool CanReadCacheWithETag(string? userId, out BookEditorDto? cache, out string? etag, out IActionResult? result)
        {
            cache = null;
            etag = null;
            result = null;

            var tracer = new LogTracer();
            ETagJsonStorage? stored = _cachingStorage.ReadJsonWithETag(tracer, $"{userId}/{USER_SESSION_FILE}");

            if (stored?.Json == null || string.IsNullOrWhiteSpace(stored.ETag))
            {
                result = NotFound();
                return false;
            }

            if (!TryDeserialize(stored.Json, out cache) || cache == null)
            {
                result = InvalidStoredJsonDataResult();
                return false;
            }

            etag = stored.ETag;
            return true;
        }


        /// <param name="request">The list of questions containing text to be reviewed.</param>
        [HttpPost, Route("review/spelling")]
        [SwaggerOperation("Creates a request for a text-spelling review transaction.",
            Tags = new[] { "review", "transaction", "BookEditor" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When either the language or the questions contain invalid values.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(SpellingCheckMdRequest), typeof(SpellingCheckMdRequestExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> PostSpellingCheckMD(
            [SwaggerParameter(Required = true)]
            [FromBody]
            SpellingCheckMdRequest request,

            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out _, out _)) return responsePr;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;

            if (string.IsNullOrWhiteSpace(request!.Text))
                return new BadRequestObjectResult(new ValidationError()
                {
                    IsFatal = true,
                    Message = Resources.SpellingCheckMissingText
                });


            SpellingCheckMdTransaction transaction = new()
            {
                UserId = userId!,
                Language = language,
                Text = request.Text
            };

            return await PostTransactionAsync(transaction, new SpellingCheckMDMessageV1());
        }


        [HttpGet, Route("review/spelling/state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.",
            Tags = new[] { "review", "state", "BookEditor" })]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(SpellingCheckMDTransactionDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(SpellingCheckMDTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult GetSpellingCheckMDState(
            [SwaggerParameter(Required =true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<SpellingCheckMdTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new SpellingCheckMDTransactionDto(transaction));
        }


        /// <param name="request">The text to be reviewed.</param>
        [HttpPost, Route("review/structuretext")]
        [SwaggerOperation("Creates a request to review a markdown text structure to improve readability and presentation.",
            Tags = new[] { "review", "transaction", "BookEditor" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When either the language or the text is missing.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(StructureTextRequest), typeof(StructureTextRequestExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> PostStructureText(
            [SwaggerParameter(Required = true)]
            [FromBody]
            StructureTextRequest request,

            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out _, out _)) return responsePr;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;

            StructureTextTransaction transaction = new()
            {
                UserId = userId!,
                Language = language,
                Content = request.Content,
                Layout = request.Layout
            };

            return await PostTransactionAsync(transaction, new StructureTextMessageV1());
        }


        [HttpGet, Route("review/structuretext/state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.",
            Tags = new[] { "review", "state", "BookEditor" })]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(StructureTextTransactionDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(StructureTextTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult GetStructureTextState(
            [SwaggerParameter(Required =true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<StructureTextTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new StructureTextTransactionDto(transaction));
        }


        /// <param name="request">Adjust the text according to user specifications.</param>
        [HttpPost, Route("semantic/contenttuner")]
        [SwaggerOperation("Creates a request to review a markdown text structure to improve readability and presentation.",
            Tags = new[] { "semantic", "transaction", "BookEditor" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When either the language, the text, or the specifications is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(ContentTunerRequest), typeof(ContentTunerRequestExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> PostContentTuner(
            [SwaggerParameter(Required = true)]
            [FromBody]
            ContentTunerRequest request,

            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out _, out _)) return responsePr;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;

            var errors = request.Settings.Valid(true);
            if (errors.Count > 0)
                return BadRequest(new ResultMessageDto(errors[0].Code, errors[0].Message!));

            ContentTunerTransaction transaction = new()
            {
                UserId = userId!,
                Language = language,
                Settings = request.Settings,
                Content = request.Content
            };

            return await PostTransactionAsync(transaction, new ContentTunerMessageV1());
        }


        [HttpGet, Route("semantic/contenttuner/state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.",
            Tags = new[] { "semantic", "state", "BookEditor" })]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(ContentTunerTransactionDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ContentTunerTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult GetContentTunerState(
            [SwaggerParameter(Required =true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<ContentTunerTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new ContentTunerTransactionDto(transaction));
        }


        /// <param name="request">Generate the text according to user specifications.</param>
        [HttpPost, Route("semantic/textexpansion")]
        [SwaggerOperation("Generates information based on the user-provided text and returns it in Markdown format.",
             Tags = new[] { "semantic", "transaction", "BookEditor" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When either the language, the text, or the specifications is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(TextExpansionRequest), typeof(TextExpansionRequestExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> PostTextExpansion(
            [SwaggerParameter(Required = true)]
            [FromBody]
            TextExpansionRequest request,

            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out _, out _)) return responsePr;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;

            TextExpansionTransaction transaction = new()
            {
                UserId = userId!,
                Language = language,
                Level = request.Level,
                Layout = request.Layout,
                Content = request.Content,
                BookTitle = request.BookTitle,
                SectionTitle = request.SectionTitle,
                ChapterTitle = request.ChapterTitle
            };

            return await PostTransactionAsync(transaction, new TextExpansionMessageV1());
        }


        [HttpGet, Route("semantic/textexpansion/state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.",
             Tags = new[] { "semantic", "state", "BookEditor" })]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(TextExpansionTransactionDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(TextExpansionTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult GetTextExpansionState(
            [SwaggerParameter(Required =true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<TextExpansionTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new TextExpansionTransactionDto(transaction));
        }


        /// <param name="request">Generate the text according to user specifications.</param>
        [HttpPost, Route("semantic/writer")]
        [SwaggerOperation("Produces content in Markdown format according to the book's structure and user-supplied material.",
             Tags = new[] { "semantic", "transaction", "BookEditor" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When either the language, the text, or the specifications is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(ContentWriterRequest), typeof(ContentWriterRequestExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> PostContentWriter(
            [SwaggerParameter(Required = true)]
            [FromBody]
            ContentWriterRequest request,

            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out _, out _)) return responsePr;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;

            ContentWriterTransaction transaction = new()
            {
                UserId = userId!,
                Book = JsonTool.Copy<Book, BookEditorDto>(request.Book)!,
                Settings = JsonTool.Copy<ContentWriterSettings, ContentWriterSettingsDto>(request.Settings)!
            };

            transaction.Settings.Language = language;

            var errors = transaction.Valid(_modelPolicies.ContentWriterRequest);
            if (errors.Length > 0)
                return BadRequest(new ResultMessageDto(errors[0].Code, errors[0].Message!));

            return await PostTransactionAsync(transaction, new ContentWriterMessageV1());
        }


        [HttpGet, Route("semantic/writer/state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.",
             Tags = new[] { "semantic", "state", "BookEditor" })]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(ContentWriterTransactionDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ContentWriterTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult GetContentWriterState(
            [SwaggerParameter(Required =true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<ContentWriterTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new ContentWriterTransactionDto(transaction));
        }


        /// <summary>
        /// Clone the book content and replace the edited data with the user's data.
        /// </summary>
        private static Book? CloneAndMergeValues(BookEditorDto request, Book originalBook)
        {
            List<ETagData> originalSections = ComputeEtags(originalBook!);
            Dictionary<string, Section> sectionsMatches = CreateSectionMatches(request, originalSections);
            Dictionary<string, Chapter> chapterMatches = CreateChapterMatches(request, originalSections);

            Book newBook = originalBook.CloneWithoutProperty<Book>("Sections");
            request.CopyMatchingProperties(newBook);

            var firstRequestedSection = request.Sections?.FirstOrDefault();
            var lastRequestedSection = request.Sections?.LastOrDefault();
            string? introductionTitle = originalBook.Sections?.FirstOrDefault()?.Chapters?.FirstOrDefault()?.Title;
            string? conclusionTitle = originalBook.Sections?.LastOrDefault()?.Chapters?.FirstOrDefault()?.Title;

            if (introductionTitle is null || conclusionTitle is null)
                return null;

            if (request.Sections != null)
                foreach (var section in request.Sections)
                {
                    Section newSection = new();

                    // Use the internal existing section if it already exists.
                    // Retrieve values from the request's model (external).                    
                    if (sectionsMatches.TryGetValue(section.ETag, out Section? smatch))
                        newSection = smatch.CloneWithoutProperty<Section>("Chapters");

                    section.CopyMatchingProperties(newSection);

                    // > Same way for chapters...
                    if (section.Chapters != null)
                        foreach (var chapter in section.Chapters)
                        {
                            Chapter newChapter = new();

                            if (chapterMatches.TryGetValue(chapter.ETag, out Chapter? schapter))
                                newChapter = schapter.Clone<Chapter>();

                            chapter.CopyMatchingProperties(newChapter);

                            // The first and last sections, which are the introduction and conclusion, cannot be renamed.
                            if (section == firstRequestedSection)
                                newChapter.Title = introductionTitle; // Use the original title
                            else if (section == lastRequestedSection)
                                newChapter.Title = conclusionTitle; // Use the original title

                            newSection.Chapters.Add(newChapter);
                        }

                    if (section.Quiz != null)
                    {
                        newSection.Quiz = new Quiz();

                        if (section.Quiz.Questions != null)
                            foreach (var question in section.Quiz.Questions)
                            {
                                QuizQuestion newQuestion = new() { Text = "" };
                                question.CopyMatchingProperties(newQuestion);
                                newSection.Quiz.Questions.Add(newQuestion);

                                if (question.Answers != null)
                                    foreach (var answer in question.Answers)
                                    {
                                        QuizAnswer newAnswer = new() { Text = "", IsRight = false };
                                        answer.CopyMatchingProperties(newAnswer);
                                        newQuestion.Answers.Add(newAnswer);
                                    }
                            }
                    }

                    newBook.Sections.Add(newSection);
                }

            return newBook;
        }

        /// <summary>
        /// Compute the ETag for each section and each chapter of the book.
        /// </summary>
        private static List<ETagData> ComputeEtags(Book original)
        {
            return [.. original!.Sections.Select(section => new ETagData()
            {
                ETag = GenerateETag(JsonTool.From(section)),
                Data = section,
                InnerData = [.. section.Chapters.Select(chapter => new ETagData()
                {
                    ETag = GenerateETag(JsonTool.From(chapter)),
                    Data = chapter
                })]
            })];
        }

        /// <summary>
        /// Generate a key association collection containing the eTag and the original book sections
        /// </summary>
        private static Dictionary<string, Section> CreateSectionMatches(
            BookEditorDto request, List<ETagData> originalSections)
        {
            var matches = new Dictionary<string, Section>();

            if (request.Sections != null)
                foreach (var reqSection in request.Sections)
                {
                    var oriMatched = originalSections.FirstOrDefault(oriSection => oriSection.ETag == reqSection.ETag);

                    if (oriMatched != null)
                        matches.Add(reqSection.ETag, (Section)oriMatched.Data);
                }

            return matches;
        }

        /// <summary>
        /// Generate a key association collection containing the eTag and the original book chapter
        /// </summary>
        private static Dictionary<string, Chapter> CreateChapterMatches(
            BookEditorDto request, List<ETagData> originalSections)
        {
            var matches = new Dictionary<string, Chapter>();

            if (request.Sections != null) // No section! Review the user-side source code
            {
                var reqChapters = request.Sections.SelectMany(section => section.Chapters ?? []);
                var oriChapters = originalSections.SelectMany(section => section.InnerData ?? []);

                foreach (var reqChapter in reqChapters)
                {
                    var oriMatched = oriChapters.Where(oriChapter => oriChapter.ETag == reqChapter.ETag).FirstOrDefault();

                    if (oriMatched != null)
                        matches.Add(reqChapter.ETag, (Chapter)oriMatched.Data!);
                }
            }

            return matches;
        }

        /// <summary>
        /// Try to write the book to the storage.
        /// </summary>
        private bool CanWriteBook(Book book, out IActionResult? result)
        {
            LogTracer tracer = new();
            string json;

            try
            {
                json = JsonTool.From(book)
                    ?? string.Empty;

                if (json.Length == 0)
                {
                    result = StatusCode(StatusCodes.Status500InternalServerError,
                        new ResultMessageDto(ApiCodes.UnknownError1, Resources.UnknownError));
                    return false;
                }
            }
            catch (Exception ex)
            {
                string error = string.Format(Resources.BookCanWriteBookFailed, typeof(Book).Name, ex.Message);
                Console.Error.WriteLine(error);

                result = StatusCode(StatusCodes.Status500InternalServerError, new ResultMessageDto(ApiCodes.BookCanWriteBookFailed, error));
                return false;
            }

            _catalogStorage.WriteJson(tracer, $"{book.Bid}.{ObjectExtensions.InitialMarkdown}", json, overwrite: true);

            if (tracer.Logs.Any(t => t.Code == AzBlobCodes.AzureBlobStorageBookWriteException))
            {
                result = StatusCode(500, Resources.AzureBlobStorageBookWriteException);
                return false;
            }

            result = null;
            return true;
        }

        /// <summary>
        /// Generates a 12-character alphanumeric ETag from the given string content.
        /// </summary>
        private static string GenerateETag(string content)
        {
            using (var sha256 = SHA256.Create())
            {
                byte[] contentBytes = Encoding.UTF8.GetBytes(content);
                byte[] hashBytes = sha256.ComputeHash(contentBytes);

                // Convert hash to Base64
                string base64Hash = Convert.ToBase64String(hashBytes);

                // Keep only alphanumeric characters
                string alphanumericHash = Regex.Replace(base64Hash, "[^a-zA-Z0-9]", "");

                // PadLeft to ensure at least 12 characters
                if (alphanumericHash.Length < 12)
                {
                    alphanumericHash = alphanumericHash.PadLeft(12, '0');
                }

                // Take first 12 characters
                return alphanumericHash.Substring(0, 12);
            }
        }

        /// <summary>
        /// Remove the user prefix from the image ID.
        /// </summary>
        private static string SanitizeUserIdFromImageId(string? imageId)
        {
            if (string.IsNullOrEmpty(imageId))
                return imageId;

            if (imageId.IndexOf('/') >= 0 && imageId.IndexOf('/') < imageId.Length - 1)
                return imageId.Substring(imageId.IndexOf('/') + 1);

            // No user prefix
            return imageId;
        }

        private static string GetCachedImageId(Guid bid, string? userId)
        {
            var rnd = Guid.NewGuid().ToString().Substring(0, 8);
            return $"{userId}/{bid}.{rnd}.{ObjectExtensions.CachedJpeg}".ToLower();
        }

        private static string ContentTypeToString(UploadImageContentTypes ContentType)
        {
            if (ContentType == UploadImageContentTypes.Jpeg)
                return "image/jpeg";
            else
                return string.Empty; // Default
        }

        private async Task<bool> CopyMediaToCache(Guid bid, string userId, Book book)
        {
            // Copy all images to the user cache and return SAS URLs
            List<CopierBlobItem> items = [];

            string? dstBookImageId = null;
            if (book.ImageUri?.Uri != null)
            {
                dstBookImageId = GetCachedImageId(bid, userId!);
                items.Add(new(book.ImageUri.Uri, dstBookImageId));
            }

            book.Sections?.ForEach(section => section.Chapters?.ForEach(chapter =>
            {
                if (chapter.ImageUri?.Uri != null)
                {
                    string dstImageId = GetCachedImageId(bid, userId!);
                    items.Add(new(chapter.ImageUri.Uri!, dstImageId) { Chapter = chapter });
                }
            }));

            var tracer = new LogTracer();

            ContainerStorageSettings source = new(storageSettings.Value.AccountName,
                storageSettings.Value.CatalogContainer, storageSettings.Value.AccountKey);

            ContainerStorageSettings destination = new(storageSettings.Value.AccountName,
                storageSettings.Value.BookEditorCachingContainer, storageSettings.Value.AccountKey);

            var copier = new AzureBlobCopier(source, destination,
                parallelism: ApiSettings.BookCachingCopierParallelism,
                sasDurationMinutes: ApiSettings.BookCachingCopierMaxMinutes, tracer);

            if (!await copier.ServerSideCopyAsync([.. items]))
                return false;


            // Replace new Uri values
            if (dstBookImageId != null)
                book.ImageUri!.Uri = dstBookImageId;

            items.Where(item => item.Chapter != null)
                .ToList()
                .ForEach(item => item.Chapter!.ImageUri!.Uri = item.DestinationId!);

            return true;
        }
    }
}
