using JbtiEvolution.OraklLearn.AdminAPI.Models;
using JbtiEvolution.OraklLearn.AdminAPI.Properties;
using JbtiEvolution.OraklLearn.Catalog.Dto.Models;
using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;
using Microsoft.Identity.Web;
using Microsoft.Net.Http.Headers;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.AdminAPI.Controllers
{
    public abstract class ControllerBase : Controller
    {
        protected readonly AzBlobStorage ProfileStorage;
        protected readonly AppSettings AppSettings;
        protected readonly OpenIdSettings OpenIdSettings;

        public ControllerBase(
            IOptions<OpenIdSettings> openIdSettings,
            IOptions<StorageSettings> storageSettings,
            IOptions<AppSettings> appSettings)
        {
            ProfileStorage = new(new(storageSettings.Value.AccountName,
                storageSettings.Value.ProfileContainer, storageSettings.Value.AccountKey));

            AppSettings = appSettings.Value;
            OpenIdSettings = openIdSettings.Value;
        }

        protected bool CanReadProfile(string id, out AdminUserProfile? profile, out IActionResult? result)
        {
            profile = null;
            result = null;
            var tracer = new LogTracer();

            string json = ProfileStorage.ReadJson(tracer, id);

            if (json == null)
            {
                result = NotFound();
                return false;
            }

            if (tracer.Logs.Any(l => l.Code == AdminApiCodes.CanNotReadProfileException1))
            {
                result = NotFound();
                return false;
            }

            if (tracer.Logs.Any(l => l.Severity == Severity.Error))
                throw new Exception(JsonTool.From(tracer.Logs));

            return TryDeserializeStoredProfile(json, id, out profile, out result);
        }

        protected bool CanReadProfileWithETag(string id, out AdminUserProfile? profile, out string? etag, out IActionResult? result)
        {
            profile = null;
            etag = null;
            result = null;
            var tracer = new LogTracer();

            ETagJsonStorage? readResult = ProfileStorage.ReadJsonWithETag(tracer, id);

            if (readResult == null)
            {
                result = NotFound();
                return false;
            }

            if (tracer.Logs.Any(l => l.Severity == Severity.Error))
                throw new Exception(JsonTool.From(tracer.Logs));

            if (!TryDeserializeStoredProfile(readResult.Json, id, out profile, out result) || profile is null)
                return false;

            // Safety measure to avoid exposing any previous justification.
            profile.CreditsJustification = null;

            etag = readResult.ETag;

            return true;
        }

        private bool TryDeserializeStoredProfile(string json, string profileId,
            out AdminUserProfile? profile, out IActionResult? result)
        {
            profile = null;
            result = null;

            ILogger<ControllerBase> logger = HttpContext.RequestServices.GetRequiredService<ILogger<ControllerBase>>();

            try
            {
                profile = JsonTool.To<AdminUserProfile>(json);
            }
            catch (JsonException ex)
            {
                logger.LogError(ex, "Invalid administrator profile JSON for {ProfileId}.", profileId);
                result = StatusCode(StatusCodes.Status500InternalServerError);
                return false;
            }

            if (profile is null)
            {
                logger.LogError("Administrator profile JSON deserialized to null for {ProfileId}.", profileId);
                result = StatusCode(StatusCodes.Status500InternalServerError);
                return false;
            }

            return true;
        }

        protected string GetDisplayName()
        {
            return HttpContext.User.FindFirst(OpenIdSettings.UserDisplayNameClaim)?.Value;
        }

        protected string GetCurrentIdentityId()
        {
            return HttpContext.User.FindFirst(OpenIdSettings.UserIdentityIdClaim)?.Value;
        }

        protected bool CanDeserialize<T>(string json, out T? obj, out IActionResult? result)
        {
            obj = default;
            result = null;

            try
            {
                obj = JsonTool.To<T>(json)!;

                if (obj == null)
                {
                    result = new BadRequestObjectResult(new ResultMessageDto(
                         AdminApiCodes.CanDeserializeFailed, Resources.CanDeserializeFailed));
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                result = new BadRequestObjectResult(new ResultMessageDto(
                    AdminApiCodes.CanDeserializeException, Resources.CanDeserializeException));

                return false;
            }
        }

        protected bool CanLanguageValid(string language, out IActionResult? response)
        {
            if (!BookSettings.IsValidLanguage(language))
            {
                response = BadRequest(new ResultMessageDto(
                    AdminApiCodes.ApiPostTask_UnsupportedLanguageCode, Resources.ApiPostTask_UnsupportedLanguageCode));
                return false;
            }

            Thread.CurrentThread.CurrentUICulture = new System.Globalization.CultureInfo(language);

            response = null;
            return true;
        }

        protected async Task<IActionResult> ProxyPost<ResponseT>(SearchRequest request, HttpClient client,
            ITokenAcquisition tokenAcquisition, string requestUri, string[] scopes, string language)
        {
            if (!CanLanguageValid(language, out var responseLg)) return responseLg;

            // Let Microsoft.Identity.Web surface incremental-consent challenges through AuthorizeForScopes.
            string accessToken = await GetCatalogAccessToken(tokenAcquisition, scopes);

            // Request
            using HttpRequestMessage httpRequest = new(HttpMethod.Post, requestUri)
            {
                Content = JsonContent.Create(request)
            };

            httpRequest.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            httpRequest.Headers.TryAddWithoutValidation("language", language);
            CopyHeader(HeaderNames.AcceptLanguage, httpRequest);

            // Response
            using HttpResponseMessage response = await client.SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead);
            string json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode
                || !CanDeserialize(json, out ResponseT? obj, out IActionResult? result))
                return StatusCode((int)response.StatusCode, json);

            return Ok(obj);
        }

        private void CopyHeader(string headerName, HttpRequestMessage request)
        {
            if (Request.Headers.TryGetValue(headerName, out Microsoft.Extensions.Primitives.StringValues value))
            {
                request.Headers.TryAddWithoutValidation(headerName, value.ToArray());
            }
        }

        private async Task<string> GetCatalogAccessToken(ITokenAcquisition tokenAcquisition, string[] scopes)
        {
            ILogger<ControllerBase> logger = HttpContext.RequestServices.GetRequiredService<ILogger<ControllerBase>>();

            try
            {
                return await tokenAcquisition.GetAccessTokenForUserAsync(scopes, user: User);
            }
            catch (MsalUiRequiredException ex)
            {
                // Keep the original exception flow so AuthorizeForScopes can still trigger the required OIDC challenge.
                logger.LogWarning(
                    ex,
                    "Catalog downstream token acquisition requires user interaction. Host={Host}; Scheme={Scheme}; Path={Path}; Scopes={Scopes}; ErrorCode={ErrorCode}; Classification={Classification}; ClaimsPresent={ClaimsPresent}",
                    Request.Host.Value,
                    Request.Scheme,
                    Request.Path.Value,
                    string.Join(' ', scopes),
                    ex.ErrorCode,
                    ex.Classification,
                    !string.IsNullOrWhiteSpace(ex.Claims));
                throw;
            }
            catch (Exception ex)
            {
                // Log enough request context to diagnose cache, consent, or redirect-uri issues without hiding the failure.
                logger.LogError(
                    ex,
                    "Catalog downstream token acquisition failed. Host={Host}; Scheme={Scheme}; Path={Path}; Scopes={Scopes}",
                    Request.Host.Value,
                    Request.Scheme,
                    Request.Path.Value,
                    string.Join(' ', scopes));
                throw;
            }
        }
    }
}
