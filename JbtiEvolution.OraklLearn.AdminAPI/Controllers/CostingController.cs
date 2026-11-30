using JbtiEvolution.OraklLearn.AdminAPI.Models;
using JbtiEvolution.OraklLearn.AdminAPI.SwaggerExamples;
using JbtiEvolution.OraklLearn.Catalog.Dto.SwaggerExamples;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.AdminAPI.Controllers;

/// <summary>
/// Exposes the default costing profile used by the OraklLearn API.
/// </summary>
[SwaggerTag(description: "The API manages the default costing profile used by the OraklLearn API.")]
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class CostingController(IOptions<OpenIdSettings> openIdSettings, IOptions<StorageSettings> storageSettings,
        IOptions<AppSettings> appSettings)
        : ControllerBase(openIdSettings, storageSettings, appSettings)
{
    private static string DefaultCostStorageId =>
        $"{ObjectExtensions.ProfileStorage_SystemPrefix}/{ObjectExtensions.ProfileStorage_DefaultCostFile}";

    /// <summary>
    /// Gets the default costing profile stored in the profile storage account.
    /// </summary>
    [HttpGet]
    [SwaggerOperation("Retrieve the default costing profile stored in the profile storage account.")]
    [SwaggerResponse(HttpCodes.BadRequest, "When the stored costing profile is invalid.", typeof(ResultMessageDto))]
    [SwaggerResponse(HttpCodes.NotFound, "When the default costing profile does not exist.")]
    [SwaggerResponse(HttpCodes.OK, "The default costing profile is returned.", typeof(CostingProfile))]
    [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
    [SwaggerResponseExample(HttpCodes.OK, typeof(CostingProfileExample))]
    [Produces("application/json")]
    public ActionResult<CostingProfile> Get()
    {
        LogTracer tracer = new();
        string? json = ProfileStorage.ReadJson(tracer, DefaultCostStorageId);

        if (json is null)
        {
            if (tracer.HasError)
            {
                var error = tracer.Logs.First(l => l.Severity == Severity.Error);
                Console.Error.WriteLine(new { error });

                return StatusCode(StatusCodes.Status500InternalServerError);
            }

            return NotFound();
        }

        if (!CanDeserialize(json, out CostingProfile? costing, out IActionResult? result) || costing is null)
            return result as ActionResult ?? StatusCode(StatusCodes.Status500InternalServerError);

        return Ok(costing);
    }

    /// <summary>
    /// Stores the default costing profile in the profile storage account.
    /// </summary>
    [HttpPost]
    [SwaggerOperation("Store the default costing profile in the profile storage account.")]
    [SwaggerResponse(HttpCodes.BadRequest, "When the costing profile is invalid.", typeof(ResultMessageDto))]
    [SwaggerResponse(HttpCodes.Forbidden, "When the authenticated user is not authorized to manage the costing profile.")]
    [SwaggerResponse(HttpCodes.OK, "The default costing profile has been stored.", typeof(CostingProfile))]
    [SwaggerRequestExample(typeof(CostingProfile), typeof(CostingProfileExample))]
    [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
    [SwaggerResponseExample(HttpCodes.OK, typeof(CostingProfileExample))]
    [Produces("application/json")]
    public ActionResult<CostingProfile> Post(
        [SwaggerParameter(Required = true)]
        [FromBody]
        CostingProfile costing)
    {
        LogTracer tracer = new();
        string json = JsonTool.From(costing);

        var reference = ProfileStorage.WriteJson(tracer, DefaultCostStorageId, json, overwrite: true);

        if (reference is null || tracer.HasError)
        {
            var error = tracer.Logs.FirstOrDefault(l => l.Severity == Severity.Error);
            if (error is not null)
                Console.Error.WriteLine(new { error });

            return StatusCode(StatusCodes.Status500InternalServerError);
        }

        return Ok(costing);
    }
}
