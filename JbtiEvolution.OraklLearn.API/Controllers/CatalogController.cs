using JbtiEvolution.OraklLearn.API.Models;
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

namespace JbtiEvolution.OraklLearn.API.Controllers
{
    [SwaggerTag(description: "The API queries the global catalog for books and exams available to all users.")]
    [Authorize]
    [AuthorizeForScopes(ScopeKeySection = "Catalog:Scopes", AuthenticationScheme = OpenIdConnectDefaults.AuthenticationScheme)]
    [ApiController]
    [Route("[controller]")]
    public class CatalogController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<ApiSettingsDto> apiSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<ServiceBusDto> serviceBusSettings,
        IHttpClientFactory httpClientFactory,
        ITokenAcquisition tokenAcquisition,
        IOptions<CatalogApiSettings> catalogSettings)
        : ControllerBase(openIdSettings, apiSettings, storageSettings, serviceBusSettings)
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
}
