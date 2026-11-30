using Microsoft.AspNetCore.Http;

namespace JbtiEvolution.OraklLearn.Instance.Core.Mutex;

public sealed class MaintenanceSimulationMiddleware
{
    private const string SimulationCookieName = "orakllearn-simulate-locked-423";
    private const string EnablePath = "/dev/simulate-locked-423/enable";
    private const string DisablePath = "/dev/simulate-locked-423/disable";

    private readonly RequestDelegate _next;
    private readonly string _redirectPath;

    public MaintenanceSimulationMiddleware(RequestDelegate next, string redirectPath)
    {
        _next = next;
        _redirectPath = NormalizeRedirectPath(redirectPath);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        PathString path = context.Request.Path;

        if (path.Equals(EnablePath, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.Cookies.Append(SimulationCookieName, "1", BuildCookieOptions(context));
            context.Response.Redirect(BuildRedirectPath(includePreviewFlag: true));
            return;
        }

        if (path.Equals(DisablePath, StringComparison.OrdinalIgnoreCase))
        {
            context.Response.Cookies.Delete(SimulationCookieName, BuildCookieOptions(context));
            context.Response.Redirect(BuildRedirectPath(includePreviewFlag: false));
            return;
        }

        if (HttpMethods.IsOptions(context.Request.Method) ||
            !IsSimulationEnabled(context.Request) ||
            !RequiresActiveMutex(context))
        {
            await _next(context);
            return;
        }

        context.Response.StatusCode = StatusCodes.Status423Locked;
        context.Response.ContentType = "text/plain; charset=utf-8";
        await context.Response.WriteAsync("Locked");
    }

    private static bool IsSimulationEnabled(HttpRequest request)
    {
        return string.Equals(request.Cookies[SimulationCookieName], "1", StringComparison.Ordinal);
    }

    private static bool RequiresActiveMutex(HttpContext context)
    {
        return context.GetEndpoint()?.Metadata.GetMetadata<RequiredUnlockedDataMutexAttribute>() is not null;
    }

    private static string NormalizeRedirectPath(string redirectPath)
    {
        if (string.IsNullOrWhiteSpace(redirectPath))
        {
            return "/";
        }

        return redirectPath.StartsWith('/') ? redirectPath : "/" + redirectPath;
    }

    private string BuildRedirectPath(bool includePreviewFlag)
    {
        if (!includePreviewFlag)
        {
            return _redirectPath;
        }

        return _redirectPath.Contains('?', StringComparison.Ordinal)
            ? $"{_redirectPath}&maintenanceLocked423=1"
            : $"{_redirectPath}?maintenanceLocked423=1";
    }

    private static CookieOptions BuildCookieOptions(HttpContext context)
    {
        return new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            MaxAge = TimeSpan.FromHours(1),
            Path = "/",
            SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps
        };
    }
}
