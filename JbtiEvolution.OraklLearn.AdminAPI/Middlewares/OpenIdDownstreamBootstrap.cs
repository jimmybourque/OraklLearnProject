using JbtiEvolution.OraklLearn.AdminAPI;
using JbtiEvolution.OraklLearn.AdminAPI.Models;
using JbtiEvolution.OraklLearn.Types.Configuring;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;
using Microsoft.Identity.Web;

namespace JbtiEvolution.OraklLearn.AdminAPI.Middlewares;

internal sealed class OpenIdDownstreamBootstrap
{
    private readonly RequestDelegate _next;
    private readonly IOptions<CatalogApiSettings> _catalogSettings;
    private readonly IOptions<AppSettings> _appSettings;

    public OpenIdDownstreamBootstrap(RequestDelegate next, IOptions<CatalogApiSettings> catalogSettings, IOptions<AppSettings> appSettings)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _catalogSettings = catalogSettings ?? throw new ArgumentNullException(nameof(catalogSettings));
        _appSettings = appSettings ?? throw new ArgumentNullException(nameof(appSettings));
    }

    public async Task InvokeAsync(HttpContext context, ITokenAcquisition tokenAcquisition)
    {
        if (!IsBootstrapRequest(context))
        {
            await _next(context);
            return;
        }

        if (context.User.Identity?.IsAuthenticated != true)
        {
            await _next(context);
            return;
        }

        try
        {
            // The portal should load only when the current session can still mint a downstream tokens.
            // > The is to prevent the portal from loading when the user is authenticated but the session
            //   is stale and cannot mint a downstream token.

            _ = await tokenAcquisition.GetAccessTokenForUserAsync(_catalogSettings.Value.Scopes, user: context.User);

            await _next(context);
        }
        catch (MsalUiRequiredException)
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            var properties = new AuthenticationProperties
            {
                RedirectUri = GetBootstrapRedirectUrl()
            };

            // Force a fresh interactive sign-in instead of silently reusing the stale browser session.
            properties.Parameters["prompt"] = "login";

            await context.ChallengeAsync(OpenIdConnectDefaults.AuthenticationScheme, properties);
        }
    }

    private string GetBootstrapRedirectUrl()
    {
        string? redirectUrl = _appSettings.Value.LogoutRedirectUrl;
        if (string.IsNullOrWhiteSpace(redirectUrl))
        {
            throw new InvalidOperationException("AppSettings:LogoutRedirectUrl is required.");
        }

        return redirectUrl;
    }

    private static bool IsBootstrapRequest(HttpContext context)
    {
        if (!HttpMethods.IsGet(context.Request.Method) &&
            !HttpMethods.IsHead(context.Request.Method))
        {
            return false;
        }

        PathString path = context.Request.Path;
        return !path.HasValue ||
            path == "/" ||
            path.StartsWithSegments("/" + Constants.IndexHtml);
    }
}
