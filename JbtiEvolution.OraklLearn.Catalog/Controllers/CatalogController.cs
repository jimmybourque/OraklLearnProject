using JbtiEvolution.OraklLearn.Catalog.Dto.Models;
using JbtiEvolution.OraklLearn.Catalog.Dto.SwaggerExamples;
using JbtiEvolution.OraklLearn.Catalog.Processors;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;
using Swashbuckle.AspNetCore.Filters;

namespace JbtiEvolution.OraklLearn.Catalog.Controllers;

[SwaggerTag("The Catalog API exposes published OraklLearn catalog operations.")]
[Authorize]
[ApiController]
[Route("[controller]")]
public sealed class CatalogController(BookCacheProcessor bookCache, ExamCacheProcessor examCache, CatalogSearchProcessor catalogSearch) : ControllerBase
{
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
        if (!CanLanguageValid(language, out var responseLg)) return responseLg;

        CatalogSearchResponse enriched = await Task.Run(() => catalogSearch.Search(request));

        return Ok(new SearchResponse()
        {
            Books = await Task.Run(() => bookCache.Search(request.Query ?? request.Keywords ?? "")),
            Exams = await Task.Run(() => examCache.Search(request.Query ?? request.Keywords ?? "")),
            Items = enriched.Items,
            NextCursor = enriched.NextCursor,
            ApproximateTotal = enriched.ApproximateTotal,
            Facets = enriched.Facets,
            AppliedQuery = enriched.AppliedQuery
        });
    }

    private bool CanLanguageValid(string language, out IActionResult? response)
    {
        if (!BookSettings.IsValidLanguage(language))
        {
            response = BadRequest(new ResultMessageDto(
                CatalogCodes.Api_UnsupportedLanguageCode, CatalogMessages.ApiPostTask_UnsupportedLanguageCode));
            return false;
        }

        Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(language);

        response = null;
        return true;
    }
}
