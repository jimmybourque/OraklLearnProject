using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The BookDeeper API allows users to generate a new book by expanding on an existing book section or chapter, offering a deeper dive into knowledge.")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class BookDeeperController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<ApiSettingsDto> apiSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<ServiceBusDto> serviceBusSettings)
        : ControllerBase(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
    {
        /// <param name="request">The user-provided information about the book.</param>
        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpPost]
        [SwaggerOperation("Generate the structure of the new book from the selected fragment of an existing book.",
            Tags = new[] { "transaction", "BookDeeper" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or settings contain invalid values.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(BookDeeperRequest), typeof(BookDeeperRequestExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [Produces("application/json")]
        public async Task<IActionResult> Post(
            [SwaggerParameter(Required =true)]
            [FromBody]
            BookDeeperRequest request,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;

            // Validate the parameters while ignoring validations for the subject and keywords that
            // will be newly generated.
            List<int> ignoreCodes = [
                TypesCodes.Model_SubjectLengthViolation,
                TypesCodes.Model_KeywordsLengthViolation
            ];

            var errors = request.Settings.Valid()
                .Where(e => !ignoreCodes.Any(c => c == e.Code)).ToArray();

            if (errors.Length > 0)
                return BadRequest(new ResultMessageDto(errors[0].Code, errors[0].Message!));


            // Subject and keywords will be regenerated from the structure of the new book.
            request.Settings.Subject = "";
            request.Settings.Keywords = "";

            BookDeeperStructureTransaction transaction = new()
            {
                UserId = userId!,
                Settings = request.Settings,
                PresentedCost = request.PresentedCost
            };

            return await PostTransactionAsync(transaction, new BookDeeperStructureMessageV1());
        }


        [HttpGet, Route("state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.",
            Tags = new[] { "state", "BookDeeper" })]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(BookDeeperStructureTransaction))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(BookDeeperStructureTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult Get(
            [SwaggerParameter(Required =true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<BookDeeperStructureTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new BookDeeperStructureTransactionDto(transaction));
        }
    }
}
