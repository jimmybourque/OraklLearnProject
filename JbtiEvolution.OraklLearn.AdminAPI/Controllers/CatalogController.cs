using JbtiEvolution.OraklLearn.AdminAPI.Models;
using JbtiEvolution.OraklLearn.Catalog.Dto.Models;
using JbtiEvolution.OraklLearn.Catalog.Dto.SwaggerExamples;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Web;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.AdminAPI.Controllers;

[ApiController]
[Authorize]
[AuthorizeForScopes(ScopeKeySection = "Catalog:Scopes", AuthenticationScheme = OpenIdConnectDefaults.AuthenticationScheme)]
[Route("api/[controller]")]
public class CatalogController(
        IOptions<StorageSettings> storageSettings,
        IOptions<AppSettings> appSettings,
        IHttpClientFactory httpClientFactory,
        ITokenAcquisition tokenAcquisition,
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<CatalogApiSettings> catalogSettings)
        : ControllerBase(openIdSettings, storageSettings, appSettings)
{
    private readonly HttpClient _catalogApi = httpClientFactory.CreateClient("CatalogApi");
    private readonly CatalogApiSettings _catalogSettings = catalogSettings.Value;

    [SwaggerOperation("Search all contents having the keywords.")]
    [SwaggerResponse(HttpCodes.BadRequest, "When the language is invalid.", typeof(ResultMessageDto))]
    [SwaggerResponse(HttpCodes.OK, "The list of books and exams has been found.", typeof(SearchResponse))]
    [SwaggerRequestExample(typeof(SearchRequest), typeof(SearchRequestExample))]
    [SwaggerResponseExample(HttpCodes.BadRequest, typeof(ResultMessageModelExample))]
    [SwaggerResponseExample(HttpCodes.OK, typeof(SearchResponseExample))]
    [HttpPost("search")]
    public async Task<IActionResult> Post(
        [FromBody]
        SearchRequest request,

        [SwaggerParameter(Required =true)]
        [FromHeader]
        string language)
    {
        return await ProxyPost<SearchResponse>(request, _catalogApi, tokenAcquisition, "catalog/search", _catalogSettings.Scopes, language);
    }
}
