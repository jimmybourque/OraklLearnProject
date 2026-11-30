using JbtiEvolution.OraklLearn.AdminAPI.Models;
using JbtiEvolution.OraklLearn.Security.Middlewares;
using JbtiEvolution.OraklLearn.Types.Configuring;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace JbtiEvolution.OraklLearn.AdminAPI.Controllers;

[ApiController]
[Route("[controller]")]
public sealed class AuthController(
        IOptions<OpenIdSettings> openIdSettings,
        IOptions<StorageSettings> storageSettings,
        IOptions<AppSettings> appSettings,
        IWebHostEnvironment environment)
        : ControllerBase(openIdSettings, storageSettings, appSettings)
{
    [HttpGet("login")]
    [AllowAnonymous]
    public IActionResult Login([FromQuery] string? returnUrl = "/")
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
            name = GetDisplayName(),
            email = GetCurrentIdentityId()
        });
    }

    private string GetLocalReturnUrl(string? returnUrl)
    {
        return !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? returnUrl
            : "/";
    }

    private string GetLogoutRedirectUrl()
    {
        // The logout target is controlled by AppSettings so deployments can switch
        // the post-logout landing page without changing the code.
        var redirectUrl = AppSettings.LogoutRedirectUrl;
        if (string.IsNullOrWhiteSpace(redirectUrl))
        {
            throw new InvalidOperationException("AppSettings:LogoutRedirectUrl is required.");
        }

        return redirectUrl;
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
