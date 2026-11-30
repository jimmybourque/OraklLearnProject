using JbtiEvolution.BnonAI.API;
using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Instance.Core.Mutex;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Messaging;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Transactions;
using JbtiEvolution.OraklLearn.Types.Validading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The ExamGenerator API creates exams from existing books. Go to namespace JbtiEvolution.OraklLearn.Types.Validading to read Question Schemas.")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class ExamGeneratorController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<ApiSettingsDto> apiSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<ServiceBusDto> serviceBusSettings)
        : ControllerBase(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
    {
        [HttpGet("schemas")]
        [SwaggerOperation("Generate an exam from an existing book.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.OK, "All question type schema definitions.", typeof(GetQuestionSchemasExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(GetQuestionSchemasExample))]
        [Produces("application/json")]
        public IActionResult GetSchemas(
            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;

            return new OkObjectResult(new GetQuestionSchemasResponse()
            {
                Questions = ValidatorFactory.GetSchemas()
            });
        }


        /// <param name="settings">Contains all parameters needed to generate an exam from the book (BID) specified in the settings.</param>
        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpPost]
        [SwaggerOperation("Generate an exam from an existing book.",
            Tags = new[] { "transaction", "ExamGenerator" })]
        [SwaggerResponse(HttpCodes.OK, "Returns the transaction ID of the task on the service side.", typeof(JobReferenceDto))]
        [SwaggerResponse(HttpCodes.BadRequest, "When the settings or the language contain an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerRequestExample(typeof(ExamSettings), typeof(ExamSettingsExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [Produces("application/json")]
        public async Task<IActionResult> Post(

            [SwaggerParameter(Required = true)]
            [FromBody]
            ExamSettings settings,

            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            var errors = settings.Valid();
            if (errors.Length > 0)
                return BadRequest(new ResultMessageDto(errors[0].Code, errors[0].Message!));

            if (profile!.Finance.Credits < settings.PresentedCost)
            {
                return new BadRequestObjectResult(new ResultMessageDto(ApiCodes.InsufficientCredit2,
                    string.Format(Properties.Resources.InsufficientCredit,
                        settings.PresentedCost, profile.Finance?.Credits)));
            }

            ExamGenerationTransaction transaction = new()
            {
                UserId = userId!,
                Settings = settings
            };

            return await PostTransactionAsync(transaction, new ExamGeneratorMessageV1());
        }


        [HttpGet, Route("state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.",
            Tags = new[] { "state", "ExamGenerator" })]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(ExamGenerationTransactionDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ExamGenerationTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult Get(
            [SwaggerParameter(Required = true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<ExamGenerationTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new ExamGenerationTransactionDto(transaction));
        }
    }
}
