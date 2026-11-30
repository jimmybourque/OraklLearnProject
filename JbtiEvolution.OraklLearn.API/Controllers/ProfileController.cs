using JbtiEvolution.BnonAI.API;
using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.API.Properties;
using JbtiEvolution.OraklLearn.API.SwaggerExamples;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The API retrieves the user's profile, including account status, transaction history, created books and exams, and financial details such as available credits and service costs.")]
    [Authorize]
    [ApiController]
    [Route("[controller]")]
    public class ProfileController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<ApiSettingsDto> apiSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<ServiceBusDto> serviceBusSettings,
        IOptions<ModelPolicies> modelPolicies)
        : ControllerBase(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
    {
        private readonly ModelPolicies _modelPolicies = modelPolicies.Value ?? throw new ArgumentException("ModelPolicies.Value");


        [HttpGet]
        [SwaggerOperation("Retrieve the user's profile defined in the bearer access token.")]
        [SwaggerResponse(HttpCodes.BadRequest, "When the language contains an invalid value.", typeof(ResultMessageDto))]
        [SwaggerResponse(HttpCodes.Forbidden, "When the user account is disabled.")]
        [SwaggerResponse(HttpCodes.OK, "The user profile is returned.", typeof(UserProfile))]
        [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
        [SwaggerResponseExample(HttpCodes.OK, typeof(UserProfileExample))]
        [Produces("application/json")]
        public IActionResult Get(
            [SwaggerParameter(Required =true)]
            [FromHeader]
            string language)
        {
            if (!HasUserName(out var responseUs, out string? userId)) return responseUs;
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;
            if (!CanReadUserProfile(userId!, out IActionResult? responsePr, out UserProfile? profile, out _)) return responsePr;


            //Loading system costs
            string? costJson = ProfileStorage.ReadJson(new LogTracer(), $"{ObjectExtensions.ProfileStorage_SystemPrefix}/{ObjectExtensions.ProfileStorage_DefaultCostFile}");

            if (costJson == null)
                return new BadRequestObjectResult(new ResultMessageDto(
                     ApiCodes.DefaultSystemCostingNotFound, Resources.DefaultSystemCostingNotFound));

            CostingProfile costing = JsonTool.To<CostingProfile>(costJson)!;

            // Use the per-user costing profile when configured; otherwise use the system default.
            profile!.Finance.Costing = profile.Finance.Costing?.HasValidValues() == true
                ? profile.Finance.Costing
                : costing;
            profile.ModelPolicies = _modelPolicies;
            profile.Events = [.. profile.Events.TakeLast(ApiSettings.ProfileEventHistory)];
            profile.Events.ForEach(e => e.AdminId = null); //Remove adminId from events for security reasons

            return new OkObjectResult(profile);
        }
    }
}
