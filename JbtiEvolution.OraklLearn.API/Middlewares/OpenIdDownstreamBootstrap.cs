using JbtiEvolution.OraklLearn.API;
using JbtiEvolution.OraklLearn.API.Models;
using JbtiEvolution.OraklLearn.Types.Configuring;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;
using Microsoft.Identity.Web;

namespace JbtiEvolution.OraklLearn.API.Middlewares;

internal sealed class OpenIdDownstreamBootstrap(
    RequestDelegate next,
    IOptions<CatalogApiSettings> catalogSettings)
{
    public async Task InvokeAsync(HttpContext context, ITokenAcquisition tokenAcquisition)
    {
        if (!IsPortalBootstrapRequest(context))
        {
            await next(context);
            return;
        }

        // Keep the public portal reachable for anonymous users.
        if (context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        try
        {
            // The portal should load only when the current session can still mint a downstream tokens.
            // > The is to prevent the portal from loading when the user is authenticated but the session
            //   is stale and cannot mint a downstream token.

            _ = await tokenAcquisition.GetAccessTokenForUserAsync(catalogSettings.Value.Scopes, user: context.User);

            await next(context);
        }
        catch (MsalUiRequiredException)
        {
            // The portal and user settings do not need a Catalog token to load.
            // Keep the successful user session and let the feature that actually
            // calls Catalog request any additional interaction when necessary.
            await next(context);
        }
    }

    private static bool IsPortalBootstrapRequest(HttpContext context)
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
