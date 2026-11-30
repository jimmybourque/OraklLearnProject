using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace JbtiEvolution.OraklLearn.Security.Middlewares;

public sealed record AzureAdAuthenticationMiddlewareOptions(
    bool ApiUsesConfiguredPages,
    bool SpaUsesNonApiRoutes,
    bool AuthorizationBeforeRequestGuard = false);

/// <summary>
/// Shared request-pipeline enforcement for the Azure AD registrations used by
/// API and AdminAPI. Service registration remains project-specific, while the
/// authentication/authorization middleware behavior is kept in one place.
/// </summary>
public static class AzureAdAuthenticationMiddleware
{
    private const string OpenIdConnectScheme = "OpenIdConnect";
    private static readonly HashSet<string> UnsafeMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Patch,
        HttpMethods.Delete
    };

    public static void UseAzureAdAuthentication(
        this WebApplication app,
        AzureAdAuthenticationMiddlewareOptions options)
    {
        string[] publicPages = app.Configuration.GetSection("OpenId:PublicPages").Get<string[]>() ?? [];
        string[] protectedPages = app.Configuration.GetSection("OpenId:ProtectedPages").Get<string[]>() ?? [];

        // Azure Application Proxy can forward a public HTTPS request to an internal
        // container host. Accept the public origin configured for the OIDC callback
        // in addition to the host seen by ASP.NET Core, while keeping CSRF protection
        // limited to that explicitly configured origin.
        Uri? configuredPublicOrigin = GetConfiguredPublicOrigin(app.Configuration["AzureAd:CallbackPath"]);

        // Applies the HTTPS/HTTP-aware SameSite and Secure attributes before
        // OpenID Connect emits its correlation cookies or signs in the user.
        app.UseCookiePolicy();
        app.UseAuthentication();

        // The authentication cookie is intentionally SameSite=None because the
        // browser must be able to return it during the cross-site OIDC callback
        // from Microsoft Entra ID. That setting also means a hostile site could
        // cause the browser to attach the authenticated cookie to a state-changing
        // request.
        //
        // Protect every authenticated POST, PUT, PATCH, or DELETE that
        // uses this cookie by requiring an Origin or Referer matching the current
        // application origin. Bearer-token requests do not rely on browser cookies
        // and therefore are not subject to this cookie-specific CSRF check.
        app.Use(async (context, next) =>
        {
            if (UnsafeMethods.Contains(context.Request.Method) &&
                context.User.Identity?.IsAuthenticated == true &&
                context.Request.Cookies.Any(cookie => cookie.Key.StartsWith("OraklLearn.", StringComparison.Ordinal)))
            {
                if (!IsSameOrigin(context, configuredPublicOrigin))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }
            }

            await next();
        });

        if (options.AuthorizationBeforeRequestGuard)
        {
            app.UseAuthorization();
        }

        app.Use(async (context, next) =>
        {
            bool isPublicVersionEndpoint =
                HttpMethods.IsGet(context.Request.Method) &&
                context.Request.Path.Equals("/api/version", StringComparison.OrdinalIgnoreCase);

            if (!isPublicVersionEndpoint && context.User.Identity?.IsAuthenticated != true)
            {
                PathString path = context.Request.Path;

                if (options.ApiUsesConfiguredPages &&
                    IsProtectedPage(path, protectedPages))
                {
                    await context.ChallengeAsync(OpenIdConnectScheme);
                    return;
                }

                bool isApiRequest = path.StartsWithSegments("/api") ||
                    (options.ApiUsesConfiguredPages &&
                     !IsAuthPath(path) &&
                     !IsOidcPath(path) &&
                     !IsConfiguredPage(path, publicPages) &&
                     !IsConfiguredPage(path, protectedPages) &&
                     !LooksLikeStaticAsset(path));

                if (isApiRequest)
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return;
                }

                if (options.SpaUsesNonApiRoutes &&
                    !IsAuthPath(path) &&
                    !IsOidcPath(path))
                {
                    await context.ChallengeAsync(OpenIdConnectScheme);
                    return;
                }
            }

            await next();
        });

        if (!options.AuthorizationBeforeRequestGuard)
        {
            app.UseAuthorization();
        }
    }

    private static bool IsProtectedPage(PathString path, string[] protectedPages)
    {
        return IsConfiguredPage(path, protectedPages) ||
            path.StartsWithSegments("/dev") ||
            path.StartsWithSegments("/swagger");
    }

    private static bool IsAuthPath(PathString path) =>
        path.StartsWithSegments("/auth");

    private static bool IsOidcPath(PathString path) =>
        path.StartsWithSegments("/signin-oidc") ||
        path.StartsWithSegments("/signout-callback-oidc");

    private static bool IsConfiguredPage(PathString path, string[] configuredPages) =>
        configuredPages.Any(configuredPath => PathMatches(path, configuredPath));

    private static bool PathMatches(PathString path, string configuredPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath)) return false;
        if (string.Equals(configuredPath, "/", StringComparison.OrdinalIgnoreCase))
            return path.Value == "/";

        return path.StartsWithSegments(
            configuredPath.StartsWith("/", StringComparison.Ordinal) ? configuredPath : $"/{configuredPath}");
    }

    private static bool LooksLikeStaticAsset(PathString path) =>
        !string.IsNullOrWhiteSpace(Path.GetExtension(path.Value));

    private static bool IsSameOrigin(HttpContext context, Uri? configuredPublicOrigin)
    {
        string? origin = context.Request.Headers.Origin.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(origin))
            return Uri.TryCreate(origin, UriKind.Absolute, out Uri? originUri) &&
                (SameOrigin(originUri, context.Request) ||
                 SameOrigin(originUri, configuredPublicOrigin));

        string? referer = context.Request.Headers.Referer.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(referer))
            return Uri.TryCreate(referer, UriKind.Absolute, out Uri? refererUri) &&
                (SameOrigin(refererUri, context.Request) ||
                 SameOrigin(refererUri, configuredPublicOrigin));

        // A cookie-authenticated state-changing request without either header
        // cannot prove that it originated from this application.
        return false;
    }

    private static bool SameOrigin(Uri candidate, HttpRequest request) =>
        string.Equals(candidate.Scheme, request.Scheme, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(candidate.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase) &&
        candidate.Port == EffectivePort(request.Scheme, request.Host.Port);

    private static bool SameOrigin(Uri candidate, Uri? configuredOrigin) =>
        configuredOrigin is not null &&
        string.Equals(candidate.Scheme, configuredOrigin.Scheme, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(candidate.Host, configuredOrigin.Host, StringComparison.OrdinalIgnoreCase) &&
        candidate.Port == EffectivePort(configuredOrigin.Scheme, configuredOrigin.Port);

    private static Uri? GetConfiguredPublicOrigin(string? callbackPath)
    {
        if (string.IsNullOrWhiteSpace(callbackPath) ||
            string.Equals(callbackPath, "__override__value__", StringComparison.Ordinal) ||
            !Uri.TryCreate(callbackPath, UriKind.Absolute, out Uri? callbackUri))
        {
            return null;
        }

        return new Uri(callbackUri.GetLeftPart(UriPartial.Authority));
    }

    private static int EffectivePort(string scheme, int? configuredPort) =>
        configuredPort is > 0
            ? configuredPort.Value
            : string.Equals(scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ? 443 : 80;
}
