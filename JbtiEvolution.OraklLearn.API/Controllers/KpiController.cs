using JbtiEvolution.OraklLearn.API.Models;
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
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "Analyzes and provides key performance indicators (KPIs)")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class KpiController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<ApiSettingsDto> apiSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<ServiceBusDto> serviceBusSettings)
        : ControllerBase(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
    {
        /// <param name="request">Analyse the text according to user specifications and KPI's.</param>
        [HttpPost, Route("content")]
        [SwaggerOperation("The content is analyzed, resulting in scores and recommendations for the text.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When either the language, the text, or the specifications is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(ContentKpiRequest), typeof(ContentKpiRequestExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> PostContent(
            [SwaggerParameter(Required = true)]
            [FromBody]
            ContentKpiRequest request,

            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out _, out _)) return responsePr;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;

            var errors = request.Valid(true);
            if (errors.Count > 0)
                return BadRequest(new ResultMessageDto(errors[0].Code, errors[0].Message!));

            ContentKpiTransaction transaction = new()
            {
                UserId = userId!,
                Language = language,
                Settings = request.Settings,
                Content = request.Content,
                Catalogs = request.Catalogs
            };

            return await PostTransactionAsync(transaction, new ContentKpiMessageV1());
        }


        [HttpGet, Route("content/state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.")]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(ContentKpiTransactionDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ContentKpiTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult GetContentState(
            [SwaggerParameter(Required =true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<ContentKpiTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new ContentKpiTransactionDto(transaction));
        }


        /// <param name="request">Give examples of both content and the KPIs used to measure their performance.</param>
        [HttpPost, Route("content/examples")]
        [SwaggerOperation("The content is reviewed for a specific KPI measure, and examples are then identified within the text.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When either the language, the text, or the specifications is invalid.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user's account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The transaction ID of the task.", typeof(JobReferenceDto))]
        [SwaggerRequestExample(typeof(ContentKpiExamplesRequest), typeof(ContentKpiExamplesRequestExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(JobReferenceExample))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [Produces("application/json")]
        public async Task<IActionResult> PostContentExamples(
            [SwaggerParameter(Required = true)]
            [FromBody]
            ContentKpiExamplesRequest request,

            [SwaggerParameter(Required = true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out _, out _)) return responsePr;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;

            ContentKpiExamplesTransaction transaction = new()
            {
                UserId = userId!,
                Language = language,
                Content = request.Content,
                Measure = JsonTool.Copy<ContentKpiMeasure, ContentKpiMeasureDto>(request.Measure)!
            };

            return await PostTransactionAsync(transaction, new ContentKpiExamplesMessageV1());
        }


        [HttpGet, Route("content/examples/state")]
        [SwaggerOperation("Get the status of the job waiting for completion on the service side.")]
        [SwaggerResponse(HttpCodes.OK, "Retrieves details about the transaction process.", typeof(ContentKpiExamplesTransactionDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled or the transaction ID is not associated with the user.")]
        [SwaggerResponse(HttpCodes.NotFound, "When the transaction could not be found.")]
        [SwaggerResponseExample(HttpCodes.OK, typeof(ContentKpiExamplesTransactionDtoExample))]
        [Produces("application/json")]
        public IActionResult GetContentExamplesState(
            [SwaggerParameter(Required =true)]
            [FromQuery]
            Guid t)
        {
            var transaction = TryGetStates<ContentKpiExamplesTransaction>(t, out IActionResult? result);

            if (transaction == null)
                return result!;

            return Ok(new ContentKpiExamplesTransactionDto(transaction));
        }
    }
}
