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
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The FinetunePrompt API refines a book's subject based on user-provided topics and keywords, generating more precise prompts for content development.")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class FinetunePromptController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<ApiSettingsDto> apiSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<ServiceBusDto> serviceBusSettings)
        : ControllerBase(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
    {
        /// <param name="request">The user-provided information about the book.</param>
        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpPost]
        [SwaggerOperation("Fine-tune the book subject using the subject and keywords provided by the user.",
            Tags = new[] { "transaction", "FinetunePrompt" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language, subject, or keywords contain an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(FinetuneRequest), typeof(FinetuneRequestExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [Produces("application/json")]
        public async Task<IActionResult> Post(
            [SwaggerParameter(Required =true)]
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Disallow)]
            FinetuneRequest request,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out _, out _)) return responsePr;

            if (!BookSettings.IsValidSubject(request.Settings.Subject, out int? sbCode, out string? sbMessage))
                return BadRequest(new ResultMessageDto(sbCode!.Value, sbMessage!));

            if (!BookSettings.AreValidKeywords(request.Settings.Keywords, out int? kwCode, out string? kwMessage))
                return BadRequest(new ResultMessageDto(kwCode!.Value, kwMessage!));

            FinetunePromptTransaction transaction = new()
            {
                UserId = userId!,
                Settings = request.Settings,
                PresentedCost = request.PresentedCost
            };

            return await PostTransactionAsync(transaction, new FinetunePromptMessageV1());
        }

        [HttpGet, Route("state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.",
            Tags = new[] { "state", "FinetunePrompt" })]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(FinetunePromptTransactionDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(FinetunePromptTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult Get(
            [SwaggerParameter(Required =true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<FinetunePromptTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new FinetunePromptTransactionDto(transaction));
        }
    }
}
