using JbtiEvolution.BnonAI.API;
using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.Properties;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The BookGenerator API enables users to generate books by specifying parameters such as language, subject, skill level, and constraints.")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class BookGeneratorController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<ApiSettingsDto> apiSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<ServiceBusDto> serviceBusSettings)
        : ControllerBase(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
    {
        /// <param name="settings">The user-provided information about the book, including the generated structure.</param>
        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpPost]
        [SwaggerOperation("Request a book generation task.",
            Tags = new[] { "transaction", "BookGenerator" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or settings contain invalid values.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(BookSettings), typeof(BookGenerationBookSettingsExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [Produces("application/json")]
        public async Task<IActionResult> Post(
            [SwaggerParameter(Required =true)]
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Disallow)]
            BookSettings settings,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out  _)) return responsePr;

            if (settings.Sections?.Count == 0)
                return BadRequest(new ResultMessageDto(ApiCodes.MissingSectionFromBookSettings,
                    Resources.MissingSectionFromBookSettings));

            var errors = settings.Valid();
            if (errors.Length > 0)
                return BadRequest(new ResultMessageDto(errors[0].Code, errors[0].Message!));

            if (settings.PresentedInvoice != null &&
                profile!.Finance.Credits < settings.PresentedInvoice!.Cost)
            {
                return new BadRequestObjectResult(new ResultMessageDto(ApiCodes.InsufficientCredit1,
                    string.Format(Resources.InsufficientCredit,
                        settings.PresentedInvoice?.Cost, profile.Finance?.Credits)));
            }

            BookGenerationTransaction transaction = new()
            {
                UserId = userId!,
                Settings = settings
            };

            return await PostTransactionAsync(transaction, new BookGeneratorMessageV1());
        }

        [HttpGet, Route("state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.",
            Tags = new[] { "state", "BookGenerator" })]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(BookGenerationTransactionDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(BookGenerationTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult Get(
            [SwaggerParameter(Required = true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<BookGenerationTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new BookGenerationTransactionDto(transaction));
        }
    }
}
