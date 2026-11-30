using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.Services;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "Immutable history, comparison, and restoration of books and exams.")]
    [Authorize]
    [ApiController]
    public sealed class ContentRevisionController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<ApiSettingsDto> apiSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<ServiceBusDto> serviceBusSettings)
        : ControllerBase(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
    {
        private readonly AzBlobStorage _catalogStorage = new(new(
            storageSettings.Value.AccountName,
            storageSettings.Value.CatalogContainer,
            storageSettings.Value.AccountKey));

        [HttpGet("/BookEditor/book/{bid}/versions")]
        [SwaggerOperation("Get the immutable revision history of a book.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or cannot access the book.")]
        [SwaggerResponse(HttpCodes.OK, "The book revision history.", typeof(ContentRevisionListResponse))]
        [SwaggerResponse(HttpCodes.ServiceUnavailable, "When revision storage is unavailable.")]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ContentRevisionListResponseExample))]
        [Produces("application/json")]
        public IActionResult GetBookVersions(
            [FromRoute] Guid bid,
            [FromHeader] string language)
        {
            if (!TryGetBookContext(bid, language, out _, out Book? book, out IActionResult? error))
                return error!;

            IReadOnlyList<ContentRevisionSummary>? revisions =
                new ContentRevisionStore(_catalogStorage).List("book", bid);

            return revisions == null
                ? StatusCode(StatusCodes.Status503ServiceUnavailable)
                : Ok(new ContentRevisionListResponse
                {
                    CurrentVersion = book!.Version,
                    Items = revisions
                });
        }

        [HttpGet("/BookEditor/book/{bid}/versions/{version:int}")]
        [SwaggerOperation("Get one immutable revision of a book.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or cannot access the book.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the requested book revision does not exist.")]
        [SwaggerResponse(HttpCodes.OK, "The requested immutable book revision.", typeof(ContentRevisionEnvelope<Book>))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(BookContentRevisionEnvelopeExample))]
        [Produces("application/json")]
        public IActionResult GetBookVersion(
            [FromRoute] Guid bid,
            [FromRoute] int version,
            [FromHeader] string language)
        {
            if (!TryGetBookContext(bid, language, out _, out _, out IActionResult? error))
                return error!;

            ContentRevisionEnvelope<Book>? revision =
                new ContentRevisionStore(_catalogStorage).Read<Book>("book", bid, version);

            return revision == null ? NotFound() : Ok(revision);
        }

        [HttpGet("/BookEditor/book/{bid}/compare")]
        [SwaggerOperation("Compare two saved or current versions of a book.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or cannot access the book.")]
        [SwaggerResponse(HttpCodes.NotFound, "When either requested book version does not exist.")]
        [SwaggerResponse(HttpCodes.OK, "The differences between the two book versions.", typeof(ContentRevisionComparison))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ContentRevisionComparisonExample))]
        [Produces("application/json")]
        public IActionResult CompareBookVersions(
            [FromRoute] Guid bid,
            [FromQuery] int fromVersion,
            [FromQuery] int toVersion,
            [FromHeader] string language)
        {
            if (!TryGetBookContext(bid, language, out _, out Book? current, out IActionResult? error))
                return error!;

            ContentRevisionStore store = new(_catalogStorage);
            Book? from = ResolveBookVersion(store, bid, fromVersion, current!);
            Book? to = ResolveBookVersion(store, bid, toVersion, current!);

            return from == null || to == null
                ? NotFound()
                : Ok(ContentRevisionComparer.Compare(from, to));
        }

        [HttpPost("/BookEditor/book/{bid}/versions/{version:int}/restore")]
        [SwaggerOperation("Restore a book revision as a new current version.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or request is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or cannot access the book.")]
        [SwaggerResponse(StatusCodes.Status409Conflict, "When expectedVersion differs from the current version.", typeof(ContentRevisionConflictResponse))]
        [SwaggerResponse(HttpCodes.NotFound, "When the requested book revision does not exist.")]
        [SwaggerResponse(HttpCodes.OK, "The restored book version.", typeof(RestoreContentRevisionResponse))]
        [SwaggerResponse(HttpCodes.ServiceUnavailable, "When current or revision storage cannot be written.")]
        [SwaggerRequestExample(typeof(RestoreContentRevisionRequest), typeof(RestoreContentRevisionRequestExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(StatusCodes.Status409Conflict, typeof(ContentRevisionConflictResponseExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(RestoreContentRevisionResponseExample))]
        [Produces("application/json")]
        public IActionResult RestoreBookVersion(
            [FromRoute] Guid bid,
            [FromRoute] int version,
            [FromHeader] string language,
            [FromBody] RestoreContentRevisionRequest request)
        {
            if (!TryGetBookContext(bid, language, out UserProfile? profile, out Book? current, out IActionResult? error))
                return error!;

            if (request.ExpectedVersion != current!.Version)
                return Conflict(new ContentRevisionConflictResponse { CurrentVersion = current.Version });

            ContentRevisionStore store = new(_catalogStorage);
            ContentRevisionEnvelope<Book>? revision = store.Read<Book>("book", bid, version);

            if (revision?.Content.Bid != bid)
                return NotFound();

            if (!HasUserName(out var responseUs, out string? userId))
                return responseUs;

            bool wasPublished = IsPublished(profile!, ContentKinds.Book, bid);

            if (!store.TryCreate("book", bid, current.Version, current.Title ?? string.Empty,
                userId!, wasPublished, ContentRevisionReason.BeforeRestore, version, current))
                return StatusCode(StatusCodes.Status503ServiceUnavailable);

            Book restored = revision.Content;
            restored.Version = current.Version + 1;

            if (!store.TryWriteCurrent($"{bid}.{ObjectExtensions.InitialMarkdown}", restored))
                return StatusCode(StatusCodes.Status503ServiceUnavailable);

            return Ok(new RestoreContentRevisionResponse
            {
                Version = restored.Version,
                RestoredFromVersion = version
            });
        }

        [HttpGet("/ExamEditor/exam/{eid}/versions")]
        [SwaggerOperation("Get the immutable revision history of an exam.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or cannot access the exam.")]
        [SwaggerResponse(HttpCodes.OK, "The exam revision history.", typeof(ContentRevisionListResponse))]
        [SwaggerResponse(HttpCodes.ServiceUnavailable, "When revision storage is unavailable.")]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ContentRevisionListResponseExample))]
        [Produces("application/json")]
        public IActionResult GetExamVersions(
            [FromRoute] Guid eid,
            [FromHeader] string language)
        {
            if (!TryGetExamContext(eid, language, out _, out Exam? exam, out IActionResult? error))
                return error!;

            IReadOnlyList<ContentRevisionSummary>? revisions =
                new ContentRevisionStore(_catalogStorage).List("exam", eid);

            return revisions == null
                ? StatusCode(StatusCodes.Status503ServiceUnavailable)
                : Ok(new ContentRevisionListResponse
                {
                    CurrentVersion = exam!.Version,
                    Items = revisions
                });
        }

        [HttpGet("/ExamEditor/exam/{eid}/versions/{version:int}")]
        [SwaggerOperation("Get one immutable revision of an exam.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or cannot access the exam.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the requested exam revision does not exist.")]
        [SwaggerResponse(HttpCodes.OK, "The requested immutable exam revision.", typeof(ContentRevisionEnvelope<Exam>))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ExamContentRevisionEnvelopeExample))]
        [Produces("application/json")]
        public IActionResult GetExamVersion(
            [FromRoute] Guid eid,
            [FromRoute] int version,
            [FromHeader] string language)
        {
            if (!TryGetExamContext(eid, language, out _, out _, out IActionResult? error))
                return error!;

            ContentRevisionEnvelope<Exam>? revision =
                new ContentRevisionStore(_catalogStorage).Read<Exam>("exam", eid, version);

            return revision == null ? NotFound() : Ok(revision);
        }

        [HttpGet("/ExamEditor/exam/{eid}/compare")]
        [SwaggerOperation("Compare two saved or current versions of an exam.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or cannot access the exam.")]
        [SwaggerResponse(HttpCodes.NotFound, "When either requested exam version does not exist.")]
        [SwaggerResponse(HttpCodes.OK, "The differences between the two exam versions.", typeof(ContentRevisionComparison))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ContentRevisionComparisonExample))]
        [Produces("application/json")]
        public IActionResult CompareExamVersions(
            [FromRoute] Guid eid,
            [FromQuery] int fromVersion,
            [FromQuery] int toVersion,
            [FromHeader] string language)
        {
            if (!TryGetExamContext(eid, language, out _, out Exam? current, out IActionResult? error))
                return error!;

            ContentRevisionStore store = new(_catalogStorage);
            Exam? from = ResolveExamVersion(store, eid, fromVersion, current!);
            Exam? to = ResolveExamVersion(store, eid, toVersion, current!);

            return from == null || to == null
                ? NotFound()
                : Ok(ContentRevisionComparer.Compare(from, to));
        }

        [HttpPost("/ExamEditor/exam/{eid}/versions/{version:int}/restore")]
        [SwaggerOperation("Restore an exam revision as a new current version.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or request is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or cannot access the exam.")]
        [SwaggerResponse(StatusCodes.Status409Conflict, "When expectedVersion differs from the current version.", typeof(ContentRevisionConflictResponse))]
        [SwaggerResponse(HttpCodes.NotFound, "When the requested exam revision does not exist.")]
        [SwaggerResponse(HttpCodes.OK, "The restored exam version.", typeof(RestoreContentRevisionResponse))]
        [SwaggerResponse(HttpCodes.ServiceUnavailable, "When current or revision storage cannot be written.")]
        [SwaggerRequestExample(typeof(RestoreContentRevisionRequest), typeof(RestoreContentRevisionRequestExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(StatusCodes.Status409Conflict, typeof(ContentRevisionConflictResponseExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(RestoreContentRevisionResponseExample))]
        [Produces("application/json")]
        public IActionResult RestoreExamVersion(
            [FromRoute] Guid eid,
            [FromRoute] int version,
            [FromHeader] string language,
            [FromBody] RestoreContentRevisionRequest request)
        {
            if (!TryGetExamContext(eid, language, out UserProfile? profile, out Exam? current, out IActionResult? error))
                return error!;

            if (request.ExpectedVersion != current!.Version)
                return Conflict(new ContentRevisionConflictResponse { CurrentVersion = current.Version });

            ContentRevisionStore store = new(_catalogStorage);
            ContentRevisionEnvelope<Exam>? revision = store.Read<Exam>("exam", eid, version);

            if (revision?.Content.Eid != eid)
                return NotFound();

            if (!HasUserName(out var responseUs, out string? userId))
                return responseUs;

            bool wasPublished = IsPublished(profile!, ContentKinds.Exam, eid);

            if (!store.TryCreate("exam", eid, current.Version, current.Title ?? string.Empty,
                userId!, wasPublished, ContentRevisionReason.BeforeRestore, version, current))
                return StatusCode(StatusCodes.Status503ServiceUnavailable);

            Exam restored = revision.Content;
            restored.Version = current.Version + 1;

            if (!store.TryWriteCurrent($"{eid.ToString().ToLower()}.{ObjectExtensions.ExamJson}", restored))
                return StatusCode(StatusCodes.Status503ServiceUnavailable);

            return Ok(new RestoreContentRevisionResponse
            {
                Version = restored.Version,
                RestoredFromVersion = version
            });
        }

        private bool TryGetBookContext(
            Guid bid,
            string language,
            out UserProfile? profile,
            out Book? book,
            out IActionResult? error)
        {
            profile = null;
            book = null;

            if (!HasUserName(out var responseUs, out string? userId))
            {
                error = responseUs;
                return false;
            }

            if (!CanLanguageValid(language, out error))
                return false;

            if (!CanReadUserProfile(userId!, out error, out profile, out _))
                return false;

            if (!IsAuthorizedBookAccess(bid, userId, profile!, out IActionResult responseAu))
            {
                error = responseAu;
                return false;
            }

            return CanReadBook(bid, out book, _catalogStorage, out error);
        }

        private bool TryGetExamContext(
            Guid eid,
            string language,
            out UserProfile? profile,
            out Exam? exam,
            out IActionResult? error)
        {
            profile = null;
            exam = null;

            if (!HasUserName(out var responseUs, out string? userId))
            {
                error = responseUs;
                return false;
            }

            if (!CanLanguageValid(language, out error))
                return false;

            if (!CanReadUserProfile(userId!, out error, out profile, out _))
                return false;

            if (!IsAuthorizedExamAccess(eid, userId, profile!, out IActionResult responseAu))
            {
                error = responseAu;
                return false;
            }

            return CanReadExam(eid, out exam, _catalogStorage, out error);
        }

        private static Book? ResolveBookVersion(
            ContentRevisionStore store,
            Guid bid,
            int version,
            Book current) =>
            version == current.Version
                ? current
                : store.Read<Book>("book", bid, version)?.Content;

        private static Exam? ResolveExamVersion(
            ContentRevisionStore store,
            Guid eid,
            int version,
            Exam current) =>
            version == current.Version
                ? current
                : store.Read<Exam>("exam", eid, version)?.Content;

        private static bool IsPublished(UserProfile profile, ContentKinds kind, Guid contentId) =>
            profile.Collection.FirstOrDefault(item => item.Kind == kind && item.Bid == contentId)?.IsPublished == true;
    }
}
