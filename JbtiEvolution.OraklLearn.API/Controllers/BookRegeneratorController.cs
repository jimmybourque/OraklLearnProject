using JbtiEvolution.BnonAI.API;
using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.Properties;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Core;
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
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The Multimedia Book Generator API allows users to create visual and audio content from their own text.")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class BookRegeneratorController(
        IOptions<OpenIdSettings> openIdSettings,
     IOptions<ApiSettingsDto> apiSettings,
     IOptions<StorageSettings> storageSettings,
     IOptions<ServiceBusDto> serviceBusSettings)
     : ControllerBase(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
    {
        /// <param name="request">The user-defined book and its specifications.</param>
        [RequiredUnlockedDataMutex(ObjectExtensions.Mutex_DataIntegrity)]
        [HttpPost]
        [SwaggerOperation("Generates the multimedia content type using a user-defined book text-content.",
            Tags = new[] { "transaction", "BookRegenerator" })]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language or settings contain invalid values.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(BookRegenerationRequest), typeof(BookRegenerationRequestExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [Produces("application/json")]
        public async Task<IActionResult> Post(
            [SwaggerParameter(Required =true)]
            [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Disallow)]
            BookRegenerationRequest request,

            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;

            var errors = request.Settings.Valid();
            if (errors.Length > 0)
                return BadRequest(new ResultMessageDto(errors[0].Code, errors[0].Message!));

            if (request.Settings.PresentedInvoice != null &&
                profile!.Finance.Credits < request.Settings.PresentedInvoice!.Cost)
            {
                return new BadRequestObjectResult(new ResultMessageDto(ApiCodes.InsufficientCredit4,
                    string.Format(Resources.InsufficientCredit,
                        request.Settings.PresentedInvoice?.Cost, profile.Finance?.Credits)));
            }

            BookRegenerationTransaction transaction = new()
            {
                UserId = userId!,
                Language = language,
                Settings = request.Settings,
                UserDefinedBook = JsonTool.Copy<Book, BookEditorDto>(request.Book)!
            };

            CopyImageUrls(request, transaction);

            return await PostTransactionAsync(transaction, new BookRegeneratorMessageV1());
        }


        [HttpGet, Route("state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.",
            Tags = new[] { "state", "BookRegenerator" })]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(BookRegenerationTransactionDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(BookRegenTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult Get(
            [SwaggerParameter(Required = true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<BookRegenerationTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new BookRegenerationTransactionDto(transaction));
        }


        /// <summary>
        /// Internal image refereences will be resolved in the service, so we can have them as relative paths here.
        /// Interal is URI instead of URL because it might not have a host. Because image-urls will not be transfered 
        /// by serialization (DTO -> internal model), they must be copied manually.
        /// </summary>
        private static void CopyImageUrls(BookRegenerationRequest request, BookRegenerationTransaction transaction)
        {
            if (!string.IsNullOrWhiteSpace(request.Book?.ImageUrl))
                transaction.UserDefinedBook!.ImageUri = new StorageUri(request.Book.ImageUrl, StorageScopes.Public);

            if (request.Book?.Sections?.Count > 0)
            {
                for (int isec = 0; isec < request.Book.Sections.Count; isec++)
                {
                    if (request.Book.Sections[isec].Chapters?.Count > 0)
                    {
                        for (int ichp = 0; ichp < request.Book.Sections[isec].Chapters!.Count; ichp++)
                        {
                            if (!string.IsNullOrWhiteSpace(request.Book.Sections[isec]?.Chapters?[ichp]?.ImageUrl))
                                transaction.UserDefinedBook!.Sections[isec].Chapters![ichp].ImageUri =
                                    new StorageUri(request.Book.Sections[isec].Chapters![ichp].ImageUrl!, StorageScopes.Public);
                        }
                    }
                }
            }
        }
    }
}
