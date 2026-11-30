using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The API generates a structure for sections and chapters of a future book based on a unique identifier (BID), providing details such as titles and related content.")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class BookStructureController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<ApiSettingsDto> apiSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<ServiceBusDto> serviceBusSettings)
        : ControllerBase(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
    {
        [HttpGet("{bid}")]
        [SwaggerOperation("Return the structure associated with the BID to the user.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains and invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The structure of the book.", typeof(BookStructureResponse))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(BookStructureResponseExample))]
        [Produces("application/json")]
        public IActionResult Get(
            [SwaggerParameter(Required =true)]
            [FromRoute]
            Guid bid,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? _, out _)) return responsePr;

            if (!CanLoadStates(bid, userId!, out Book? book,
                out BookSettings? settings, out IActionResult? result)) return result;


            BookStructure structure = new();
            structure.Title = book!.Title;

            foreach (var section in book.Sections)
            {
                BookStructureSection rSection = new() { Title = section.Title };

                foreach (var chapter in section.Chapters)
                    rSection.Chapters.Add(new BookStructureChapter()
                    {
                        Title = chapter.Title,
                    });

                if (rSection.Chapters.Count > 0)
                    structure.Sections.Add(rSection);
            }

            BookStructureResponse response = new()
            {
                Settings = settings,
                Structure = structure
            };

            return Ok(response);
        }


        /// <param name="request">The user-provided information about the book.</param>
        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpPost]
        [SwaggerOperation("Request elaboration of the book structure using the information provided by the user.",
            Tags = new[] { "transaction", "BookStructure" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or settings contain invalid values.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(BookStructureRequest), typeof(BookStructureRequestExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [Produces("application/json")]
        public async Task<IActionResult> Post(
            [SwaggerParameter(Required =true)]
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Disallow)]
            BookStructureRequest request,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            #region Validations
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            var errors = request.Settings.Valid();
            if (errors.Length > 0)
                return BadRequest(new ResultMessageDto(errors[0].Code, errors[0].Message!));
            #endregion


            BookStructureTransaction transaction = new()
            {
                UserId = userId!,
                Settings = request.Settings
            };

            return await PostTransactionAsync(transaction, new BookStructureMessageV1());
        }


        [HttpGet, Route("state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.",
            Tags = new[] { "state", "BookStructure" })]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(BookStructureTransaction))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(BookStructureTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult Get(
            [SwaggerParameter(Required =true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<BookStructureTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new BookStructureTransactionDto(transaction));
        }


        private bool CanLoadStates(Guid bid, string username, out Book? book,
            out BookSettings? settings, out IActionResult? result)
        {
            book = null;
            settings = null;
            result = null;

            string uri = $"{bid}.json";
            string json = TracingStorage.ReadJson(new LogTracer(), uri);

            if (json == null)
            {
                result = NotFound();
                return false;
            }

            if (!TryDeserialize(json, out NeutralTransaction? transaction))
            {
                result = InvalidStoredJsonDataResult();
                return false;
            }

            switch (transaction!.Schema)
            {
                case BookGenerationTransaction.SCHEMA:
                    return CanGetGenerationTransaction(json, username, out book, out settings, out result);
                case BookRegenerationTransaction.SCHEMA:
                    return CanGetRegenerationTransaction(json, username, out book, out settings, out result);
                default:
                    result = BadRequest();
                    return false;
            }
        }


        private bool CanGetGenerationTransaction(string json, string username,
            out Book? book, out BookSettings? settings, out IActionResult? result)
        {
            book = null;
            result = null;
            settings = null;

            if (json == null)
            {
                result = NotFound();
                return false;
            }

            if (!TryDeserialize(json, out BookGenerationTransaction? transaction))
            {
                result = InvalidStoredJsonDataResult();
                return false;
            }


            // Remove the user condition if anyone can use a book generated for another user.
            if (transaction == null || transaction.UserId != username)
            {
                result = NotFound();
                return false;
            }

            book = transaction.Books.LastOrDefault()?.Book;

            // A structure does not exist if the transaction is not completed.
            if (book == null || transaction.State != States.Completed)
            {
                result = NotFound();
                return false;
            }

            settings = transaction.Settings;
            return true;
        }


        private bool CanGetRegenerationTransaction(string json, string username,
            out Book? book, out BookSettings? settings, out IActionResult? result)
        {
            book = null;
            result = null;
            settings = null;

            if (json == null)
            {
                result = NotFound();
                return false;
            }

            if (!TryDeserialize(json, out BookRegenerationTransaction? transaction))
            {
                result = InvalidStoredJsonDataResult();
                return false;
            }

            if (transaction == null || transaction.Settings == null)
            {
                result = NotFound();
                return false;
            }

            book = transaction.UserDefinedBook;
            settings = new()
            {
                AudioEnabled = transaction.Settings.AudioEnabled,
                BookImageEnabled = transaction.Settings.BookImageEnabled,
                ChapterImageEnabled = transaction.Settings.ChapterImageEnabled,
                Voice = transaction.Settings.Voice,
                QuizEnabled = transaction.Settings.QuizEnabled,
                SourceEnabled = transaction.Settings.SourceEnabled,
                PresentedInvoice = transaction.Settings.PresentedInvoice
            };

            // A structure does not exist if the transaction is not completed.
            if (book == null || transaction.State != States.Completed)
            {
                result = NotFound();
                return false;
            }

            return true;
        }
    }
}
