using JbtiEvolution.OraklLearn.API;
using JbtiEvolution.OraklLearn.Security.Middlewares;
using JbtiEvolution.OraklLearn.Types.Configuring;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace JbtiEvolution.OraklLearn.API.Controllers;

[ApiController]
[Route("[controller]")]
public sealed class AuthController(IConfiguration configuration, 
    IOptions<OpenIdSettings> openIdSettings,
    IWebHostEnvironment environment) : Controller
{
    [HttpGet("login")]
    [AllowAnonymous]
    public IActionResult Login([FromQuery] string? returnUrl = Constants.IndexHtml)
    {
        return Challenge(new AuthenticationProperties
        {
            RedirectUri = GetLocalReturnUrl(returnUrl)
        }, OpenIdConnectDefaults.AuthenticationScheme);
    }

    [HttpGet("logout")]
    [AllowAnonymous]
    public IActionResult Logout()
    {
        return SignOut(
            new AuthenticationProperties { RedirectUri = GetLogoutRedirectUrl() },
            CookieAuthenticationDefaults.AuthenticationScheme,
            OpenIdConnectDefaults.AuthenticationScheme);
    }

    [HttpGet("access-denied")]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return PhysicalFile(Path.Combine(environment.WebRootPath, "access-denied.html"), "text/html");
    }

    [HttpGet("access-denied.js")]
    [AllowAnonymous]
    public IActionResult AccessDeniedScript()
    {
        return PhysicalFile(Path.Combine(environment.WebRootPath, "access-denied.js"), "text/javascript");
    }

    [HttpGet("error")]
    [AllowAnonymous]
    public IActionResult AuthenticationError([FromQuery] string? code)
    {
        var (title, message) = code switch
        {
            AuthenticationFailureCodes.InvalidClientSecret => (
                "Sign-in configuration issue",
                "The Microsoft Entra ID client secret configured for this application is invalid or expired. Contact an administrator to update it, then try again."),
            AuthenticationFailureCodes.ExpiredClientSecret => (
                "Sign-in configuration issue",
                "The Microsoft Entra ID client secret configured for this application has expired. Contact an administrator to update it, then try again."),
            AuthenticationFailureCodes.RedirectUriMismatch => (
                "Sign-in configuration issue",
                "The Microsoft Entra ID redirect URI does not match this application. Contact an administrator to update the application registration."),
            AuthenticationFailureCodes.CorrelationFailed => (
                "Sign-in session expired",
                "The sign-in session cookie was not returned by the browser. Clear this site's cookies and try again."),
            AuthenticationFailureCodes.NonceFailed => (
                "Sign-in session expired",
                "The sign-in validation token is no longer valid. Start the sign-in process again."),
            _ => (
                "Sign-in could not be completed",
                "Try again. If the problem continues, contact an administrator.")
        };

        return new ContentResult
        {
            Content = BuildAuthenticationErrorPage(title, message),
            ContentType = "text/html; charset=utf-8",
            StatusCode = StatusCodes.Status500InternalServerError
        };
    }

    [HttpGet("me")]
    [AllowAnonymous]
    public IActionResult Me()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized();
        }

        return Ok(new
        {
            isAuthenticated = true,
            name = HttpContext.User.FindFirst(openIdSettings.Value.UserDisplayNameClaim)?.Value,
            email = HttpContext.User.FindFirst(openIdSettings.Value.UserIdentityIdClaim)?.Value
        });
    }

    private string GetLocalReturnUrl(string? returnUrl)
    {
        return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? returnUrl
            : Constants.IndexHtml;
    }

    private string GetLogoutRedirectUrl()
    {
        var redirectUrl = configuration["ApiSettings:LogoutRedirectUrl"];
        return !string.IsNullOrWhiteSpace(redirectUrl) &&
            !string.Equals(redirectUrl, "__override__value__", StringComparison.Ordinal)
                ? redirectUrl
                : Constants.IndexHtml;
    }

    private static string BuildAuthenticationErrorPage(string title, string message) => $"""
        <!doctype html>
        <html lang="en">
        <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{title}</title>
        </head>
        <body style="font-family:Segoe UI,Arial,sans-serif;max-width:42rem;margin:10vh auto;padding:0 1.5rem;color:#1f2937">
            <main>
                <h1>{title}</h1>
                <p>{message}</p>
                <p><a href="/auth/login">Try again</a></p>
            </main>
        </body>
        </html>
        """;
}
