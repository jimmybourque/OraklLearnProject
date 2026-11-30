using JbtiEvolution.OraklLearn.Security.Caching;
using JbtiEvolution.OraklLearn.Security.Configuration;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.TokenCacheProviders.Distributed;
using Microsoft.IdentityModel.Tokens;
using System.Text.RegularExpressions;

namespace JbtiEvolution.OraklLearn.Security.Middlewares;

/// <summary>Shared Azure AD service registration used by API and AdminAPI.</summary>
public static class AzureAdRegistrationService
{
    private const string DefaultCallbackPath = "/signin-oidc";
    private const string DefaultSignedOutCallbackPath = "/signout-callback-oidc";

    public sealed record Options(
        string ApplicationName,
        string CookieName,
        string? LegacyPortalCallbackPath = null,
        Action<IServiceCollection, IConfigurationSection>? ConfigureRoles = null,
        TimeSpan? TokenCacheDefaultExpiration = null,
        string TokenCacheFileExtension = ".json",
        string? TokenCacheReadFailureMessage = null);

    public static void AddAzureAdAuthentication(
        WebApplicationBuilder builder,
        Options registrationOptions)
    {
        AuthenticationStorageOptions storageOptions = builder.Configuration
            .GetSection(AuthenticationStorageOptions.SectionName)
            .Get<AuthenticationStorageOptions>() ?? new();

        storageOptions.Validate();

        var azureAd = builder.Configuration.GetSection("AzureAd");
        var azureInstance = azureAd["Instance"]?.TrimEnd('/');
        var tenantId = azureAd["TenantId"] ?? throw new InvalidOperationException("AzureAd:TenantId is required.");
        var clientId = azureAd["ClientId"] ?? throw new InvalidOperationException("AzureAd:ClientId is required.");
        var audience = azureAd["Audience"] ?? clientId;
        var clientSecret = azureAd["ClientSecret"];

        registrationOptions.ConfigureRoles?.Invoke(builder.Services, builder.Configuration.GetSection("OpenId:Roles"));

        var configuredCallback = GetConfiguredValue(azureAd["CallbackPath"], registrationOptions.LegacyPortalCallbackPath);
        var absoluteCallbackUri = GetAbsoluteCallbackUri(configuredCallback);
        var callbackPath = GetCallbackPath(configuredCallback, absoluteCallbackUri);
        var callbackRedirectUri = absoluteCallbackUri?.AbsoluteUri;
        var signedOutCallbackRedirectUri = GetSignedOutCallbackRedirectUri(absoluteCallbackUri);
        var requiresSecureCookies = RequiresSecureCookies(callbackRedirectUri);
        var identityAzureAd = CreateIdentityAzureAdSection(azureAd, callbackPath);
        var catalogScopes = builder.Configuration.GetSection("Catalog:Scopes").Get<string[]>() ?? [];

        ConfigureDataProtection(builder, registrationOptions.ApplicationName, storageOptions.AuthenticationCookiesDirectory!);

        if (string.IsNullOrWhiteSpace(clientSecret) || clientSecret == "__override__value__")
            throw new InvalidOperationException("AzureAd:ClientSecret is required for downstream Catalog API access.");

        bool authenticationDiagnosticsEnabled = builder.Environment.IsDevelopment();
        var authentication = builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
            .AddMicrosoftIdentityWebApp(
                identityAzureAd,
                openIdConnectScheme: OpenIdConnectDefaults.AuthenticationScheme,
                cookieScheme: CookieAuthenticationDefaults.AuthenticationScheme,
                subscribeToOpenIdConnectMiddlewareDiagnosticsEvents: authenticationDiagnosticsEnabled)
            .EnableTokenAcquisitionToCallDownstreamApi(catalogScopes);

        builder.Services.Configure<CookiePolicyOptions>(options =>
        {
            options.OnAppendCookie = context =>
            {
                if (!IsAuthenticationCookie(context.CookieName)) return;

                // SameSite=None is accepted only with Secure. Use it for a
                // browser-facing HTTPS request; use Lax for an HTTP request.
                context.CookieOptions.SameSite = context.Context.Request.IsHttps
                    ? SameSiteMode.None
                    : SameSiteMode.Lax;
                context.CookieOptions.Secure = context.Context.Request.IsHttps;
            };
        });

        var directory = storageOptions.MSALTokenCacheDirectory!;
        builder.Services.AddSingleton<IDistributedCache>(_ =>
            new FileDistributedCache(new FileDistributedCacheOptions
            {
                DirectoryPath = directory,
                DefaultExpiration = registrationOptions.TokenCacheDefaultExpiration ?? TimeSpan.FromDays(14),
                FileExtension = registrationOptions.TokenCacheFileExtension,
                ReadFailureMessage = registrationOptions.TokenCacheReadFailureMessage ??
                    "Failed to read cache entry for key '{0}' from file '{1}'. Restart the browser."
            }));

        builder.Services.Configure<MsalDistributedTokenCacheAdapterOptions>(options => options.DisableL1Cache = false);
        authentication.AddDistributedTokenCaches();

        builder.Services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
        {
            options.Cookie.Name = registrationOptions.CookieName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = requiresSecureCookies ? SameSiteMode.None : SameSiteMode.Lax;

            if (requiresSecureCookies) 
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;

            options.LoginPath = "/auth/login";
            options.LogoutPath = "/auth/logout";
            options.AccessDeniedPath = "/auth/access-denied";

            options.Events.OnRedirectToAccessDenied = context =>
            {
                if (context.Request.Headers.Accept.Any(value => value?.Contains("text/html", StringComparison.OrdinalIgnoreCase) == true))
                    context.Response.Redirect(context.RedirectUri);
                else
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;

                return Task.CompletedTask;
            };

            var signingInHandler = options.Events.OnSigningIn;
            options.Events.OnSigningIn = async context =>
            {
                LogAuthenticationStage(context.HttpContext, authenticationDiagnosticsEnabled, "cookie-signing-in");
                if (signingInHandler is not null) await signingInHandler(context);
            };

            var signedInHandler = options.Events.OnSignedIn;
            options.Events.OnSignedIn = async context =>
            {
                if (signedInHandler is not null) await signedInHandler(context);
                LogAuthenticationStage(context.HttpContext, authenticationDiagnosticsEnabled, "cookie-signed-in");
            };
        });

        builder.Services.Configure<OpenIdConnectOptions>(OpenIdConnectDefaults.AuthenticationScheme, options =>
        {
            options.Authority = $"{azureInstance}/{tenantId}/v2.0";
            options.ClientId = clientId;
            options.ClientSecret = clientSecret;
            options.CallbackPath = callbackPath;
            options.SignedOutCallbackPath = DefaultSignedOutCallbackPath;
            // Microsoft.Identity.Web stores downstream tokens in its distributed
            // MSAL cache. Keeping copies in the authentication cookie makes the
            // cookie unnecessarily large and can cause HTTP 431 responses.
            options.SaveTokens = false;
            options.UsePkce = true;
            // The existing portal registration uses /index.html as its callback.
            // After a successful callback the browser is redirected to that same
            // page without OIDC parameters. Let that ordinary page request reach
            // the static-file middleware instead of treating it as a failed OIDC
            // response with an empty state.
            options.SkipUnrecognizedRequests = true;
            // SameSite=None requires Secure in modern browsers. A relative
            // callback path cannot establish that requirement at startup;
            // Lax still permits the top-level OpenID Connect callback GET.
            var openIdCookieSameSite = requiresSecureCookies ? SameSiteMode.None : SameSiteMode.Lax;
            options.CorrelationCookie.SameSite = openIdCookieSameSite;
            options.NonceCookie.SameSite = openIdCookieSameSite;

            if (requiresSecureCookies)
            {
                options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
                options.NonceCookie.SecurePolicy = CookieSecurePolicy.Always;
            }

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidAudiences = [clientId, audience],
                RoleClaimType = "roles"
            };

            foreach (var scope in catalogScopes.Where(scope => !options.Scope.Contains(scope))) 
                options.Scope.Add(scope);

            var redirectHandler = options.Events.OnRedirectToIdentityProvider;
            options.Events.OnRedirectToIdentityProvider = async context =>
            {
                LogAuthenticationStage(context.HttpContext, authenticationDiagnosticsEnabled, "redirect-to-identity-provider");
                if (redirectHandler is not null) await redirectHandler(context);
                if (!string.IsNullOrWhiteSpace(callbackRedirectUri)) context.ProtocolMessage.RedirectUri = callbackRedirectUri;

                // An HTTP localhost callback cannot return the correlation cookie
                // on Entra's cross-site form POST (SameSite=Lax). Use a top-level
                // GET callback there; HTTPS keeps the provider default response mode.
                if (!context.Request.IsHttps)
                    context.ProtocolMessage.ResponseMode = "query";
            };

            var signOutHandler = options.Events.OnRedirectToIdentityProviderForSignOut;
            options.Events.OnRedirectToIdentityProviderForSignOut = async context =>
            {
                if (signOutHandler is not null) await signOutHandler(context);
                var loginHint = context.HttpContext.User.FindFirst("login_hint")?.Value;
                if (!string.IsNullOrWhiteSpace(loginHint)) context.ProtocolMessage.SetParameter("logout_hint", loginHint);
                if (!string.IsNullOrWhiteSpace(signedOutCallbackRedirectUri)) context.ProtocolMessage.PostLogoutRedirectUri = signedOutCallbackRedirectUri;
            };

            var authorizationCodeHandler = options.Events.OnAuthorizationCodeReceived;
            options.Events.OnAuthorizationCodeReceived = async context =>
            {
                LogAuthenticationStage(context.HttpContext, authenticationDiagnosticsEnabled, "authorization-code-received");

                try
                {
                    if (!string.IsNullOrWhiteSpace(callbackRedirectUri) && absoluteCallbackUri is not null)
                    {
                        if (context.TokenEndpointRequest is not null)
                        {
                            // Code redemption must use the same public redirect URI sent to Entra ID.
                            context.TokenEndpointRequest.RedirectUri = callbackRedirectUri;
                        }

                        var request = context.HttpContext.Request;
                        var originalScheme = request.Scheme;
                        var originalHost = request.Host;
                        try
                        {
                            // Microsoft.Identity.Web derives its MSAL redirect URI from the current
                            // request. Temporarily expose the public proxy address during redemption.
                            request.Scheme = absoluteCallbackUri.Scheme;
                            request.Host = HostString.FromUriComponent(absoluteCallbackUri);
                            if (authorizationCodeHandler is not null) await authorizationCodeHandler(context);
                        }
                        finally
                        {
                            request.Scheme = originalScheme;
                            request.Host = originalHost;
                        }

                        LogAuthenticationStage(context.HttpContext, authenticationDiagnosticsEnabled, "authorization-code-redeemed");
                        return;
                    }

                    if (authorizationCodeHandler is not null) await authorizationCodeHandler(context);
                    LogAuthenticationStage(context.HttpContext, authenticationDiagnosticsEnabled, "authorization-code-redeemed");
                }
                catch (Exception exception)
                {
                    LogAuthenticationFailure(context.HttpContext, authenticationDiagnosticsEnabled, "authorization-code-failed", exception);
                    throw;
                }
            };

            var messageReceivedHandler = options.Events.OnMessageReceived;
            options.Events.OnMessageReceived = async context =>
            {
                LogAuthenticationStage(context.HttpContext, authenticationDiagnosticsEnabled, "message-received");
                if (messageReceivedHandler is not null) await messageReceivedHandler(context);
            };

            var tokenValidatedHandler = options.Events.OnTokenValidated;
            options.Events.OnTokenValidated = async context =>
            {
                LogAuthenticationStage(context.HttpContext, authenticationDiagnosticsEnabled, "token-validated");
                if (tokenValidatedHandler is not null) await tokenValidatedHandler(context);
            };

            var ticketReceivedHandler = options.Events.OnTicketReceived;
            options.Events.OnTicketReceived = async context =>
            {
                LogAuthenticationStage(context.HttpContext, authenticationDiagnosticsEnabled, "ticket-received");
                if (ticketReceivedHandler is not null) await ticketReceivedHandler(context);
            };

            var authenticationFailedHandler = options.Events.OnAuthenticationFailed;
            options.Events.OnAuthenticationFailed = async context =>
            {
                LogAuthenticationFailure(context.HttpContext, authenticationDiagnosticsEnabled, "authentication-failed", context.Exception);
                if (authenticationFailedHandler is not null) await authenticationFailedHandler(context);
            };

            var failureHandler = options.Events.OnRemoteFailure;

            options.Events.OnRemoteFailure = async context =>
            {
                LogAuthenticationFailure(context.HttpContext, authenticationDiagnosticsEnabled, "remote-failure", context.Failure);

                try
                {
                    if (failureHandler is not null) await failureHandler(context);
                }
                catch (Exception exception)
                {
                    LogAuthenticationFailure(context.HttpContext, authenticationDiagnosticsEnabled, "remote-failure-handler-failed", exception);
                }

                if (context.Response.HasStarted) return;
                context.HandleResponse();
                var failureCode = AuthenticationFailureCodes.FromException(context.Failure);
                context.Response.Redirect($"/auth/error?code={Uri.EscapeDataString(failureCode)}");
            };
        });
    }

    private static string? GetConfiguredValue(string? value, string? legacyPath = null)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            string.Equals(value, "__override__value__", StringComparison.Ordinal))
            return null;

        if (legacyPath is null) return value;

        if (Uri.TryCreate(value, UriKind.Absolute, out var absoluteValue))
            return string.Equals(absoluteValue.AbsolutePath, legacyPath, StringComparison.OrdinalIgnoreCase) ? null : value;

        var normalizedPath = value.StartsWith("/", StringComparison.Ordinal) ? value : $"/{value}";
        return string.Equals(normalizedPath, legacyPath, StringComparison.OrdinalIgnoreCase) ? null : value;
    }

    private static PathString GetCallbackPath(string? configured, Uri? absolute)
    {
        if (absolute is not null)
            return new PathString(absolute.AbsolutePath);
        else
            return string.IsNullOrWhiteSpace(configured) ? new PathString(DefaultCallbackPath) :

        new PathString(configured.StartsWith('/') ? configured : "/" + configured);
    }

    private static Uri? GetAbsoluteCallbackUri(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value, UriKind.Absolute, out var uri))
            return null;

        if (uri.Scheme != Uri.UriSchemeHttps && !(uri.Scheme == Uri.UriSchemeHttp && IsLoopback(uri.Host)))
            throw new InvalidOperationException("AzureAd:CallbackPath absolute URLs must use https, except localhost development URLs.");

        if (!string.IsNullOrEmpty(uri.Query) || !string.IsNullOrEmpty(uri.Fragment) || uri.AbsolutePath == "/")
            throw new InvalidOperationException("AzureAd:CallbackPath must contain a callback route without query or fragment.");

        return uri;
    }

    private static IConfigurationSection CreateIdentityAzureAdSection(IConfigurationSection source, PathString callbackPath)
    {
        var values = source.GetChildren().Where(item => item.Value is not null)
            .ToDictionary(item => $"AzureAd:{item.Key}", item => item.Value);

        values["AzureAd:CallbackPath"] = callbackPath.Value ?? DefaultCallbackPath;

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build().GetSection("AzureAd");
    }

    private static string? GetSignedOutCallbackRedirectUri(Uri? callback)
    {
        if (callback is null)
            return null;

        return (string?)new UriBuilder(callback) { Path = DefaultSignedOutCallbackPath, Query = string.Empty, Fragment = string.Empty }.Uri.AbsoluteUri;
    }

    private static bool RequiresSecureCookies(string? callback) => Uri.TryCreate(callback, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;

    private static bool IsAuthenticationCookie(string cookieName) =>
        cookieName.StartsWith("OraklLearn.", StringComparison.Ordinal) ||
        cookieName.StartsWith(".AspNetCore.Correlation.", StringComparison.Ordinal) ||
        cookieName.StartsWith(".AspNetCore.OpenIdConnect.Nonce.", StringComparison.Ordinal);

    private static void LogAuthenticationStage(HttpContext context, bool enabled, string stage)
    {
        if (!enabled) return;

        var logger = context.RequestServices.GetService<ILoggerFactory>()?.CreateLogger("OraklLearn.Security.OpenIdConnect");
        logger?.LogInformation(
            "OIDC {Stage}; trace={TraceIdentifier}; {Method} {Path}; https={IsHttps}; authenticated={IsAuthenticated}; authCookies={AuthenticationCookieCount}",
            stage,
            context.TraceIdentifier,
            context.Request.Method,
            context.Request.Path,
            context.Request.IsHttps,
            context.User.Identity?.IsAuthenticated == true,
            context.Request.Cookies.Keys.Count(IsAuthenticationCookie));
    }

    private static void LogAuthenticationFailure(HttpContext context, bool enabled, string stage, Exception? exception)
    {
        if (!enabled) return;

        var logger = context.RequestServices.GetService<ILoggerFactory>()?.CreateLogger("OraklLearn.Security.OpenIdConnect");
        logger?.LogError(
            "OIDC {Stage}; trace={TraceIdentifier}; {Method} {Path}; failureCode={FailureCode}; exception={ExceptionSummary}",
            stage,
            context.TraceIdentifier,
            context.Request.Method,
            context.Request.Path,
            AuthenticationFailureCodes.FromException(exception),
            CreateSafeExceptionSummary(exception));
    }

    private static string CreateSafeExceptionSummary(Exception? exception)
    {
        if (exception is null) return "none";

        var summaries = new List<string>();
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            var message = Regex.Replace(
                current.Message,
                "(?i)(client_secret|code|id_token|access_token|refresh_token|state)=?[^\\s&;,]+",
                "$1=[REDACTED]");
            summaries.Add($"{current.GetType().Name}: {message}");
        }

        return string.Join(" --> ", summaries).Length <= 1200
            ? string.Join(" --> ", summaries)
            : string.Join(" --> ", summaries)[..1200];
    }

    private static bool IsLoopback(string host) => host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host == "127.0.0.1";

    private static void ConfigureDataProtection(WebApplicationBuilder builder, string applicationName, string directory)
    {
        Directory.CreateDirectory(directory);
        builder.Services.AddDataProtection().SetApplicationName(applicationName).PersistKeysToFileSystem(new DirectoryInfo(directory));
    }
}
