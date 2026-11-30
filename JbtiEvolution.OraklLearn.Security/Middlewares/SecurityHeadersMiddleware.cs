using JbtiEvolution.OraklLearn.Security.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Options;

namespace JbtiEvolution.OraklLearn.Security.Middlewares;

/// <summary>
/// Adds browser security headers to API, static-file and fallback responses.
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly SecurityHeadersSettings _settings;

    public SecurityHeadersMiddleware(RequestDelegate next, IOptions<SecurityHeadersSettings> settings)
    {
        _next = next;
        _settings = settings.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!_settings.Enabled)
        {
            await _next(context);
            return;
        }

        // This option is intended for deployments where this application is the
        // TLS endpoint. With a reverse proxy, process forwarded headers first so
        // Request.IsHttps reflects the original public request.
        if (_settings.EnforceHttps && !context.Request.IsHttps)
        {
            var httpsUrl = UriHelper.BuildAbsolute(
                "https",
                context.Request.Host,
                context.Request.PathBase,
                context.Request.Path,
                context.Request.QueryString);

            context.Response.Redirect(httpsUrl, permanent: true, preserveMethod: true);
            return;
        }

        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["Referrer-Policy"] = _settings.ReferrerPolicy;
        headers["Permissions-Policy"] = _settings.PermissionsPolicy;
        headers["Content-Security-Policy"] = BuildContentSecurityPolicy();

        // HSTS is meaningful only on the HTTPS representation of a response.
        // Forwarded headers must be processed before this middleware when TLS is
        // terminated by a trusted reverse proxy.
        if (_settings.EnableHsts && context.Request.IsHttps)
        {
            var hsts = $"max-age={_settings.HstsMaxAgeSeconds}";
            if (_settings.HstsIncludeSubDomains)
                hsts += "; includeSubDomains";
            if (_settings.HstsPreload)
                hsts += "; preload";

            headers["Strict-Transport-Security"] = hsts;
        }

        await _next(context);
    }

    private string BuildContentSecurityPolicy()
    {
        string policy = _settings.ContentSecurityPolicy;
        policy = AppendSources(policy, "connect-src", _settings.AllowedServerOrigins);
        policy = AppendSources(policy, "connect-src", _settings.AllowedBlobOrigins);
        policy = AppendSources(policy, "img-src", _settings.AllowedBlobOrigins);
        policy = AppendSources(policy, "media-src", _settings.AllowedBlobOrigins);
        return policy;
    }

    private static string AppendSources(string policy, string directive, IEnumerable<string>? configuredSources)
    {
        string[] sources = (configuredSources ?? [])
            .Select(source => source?.Trim())
            .Where(source => !string.IsNullOrWhiteSpace(source) && !source.Contains(';'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray()!;

        if (sources.Length == 0)
            return policy;

        List<string> directives = policy
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        int directiveIndex = directives.FindIndex(value =>
            value.Equals(directive, StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith($"{directive} ", StringComparison.OrdinalIgnoreCase));

        if (directiveIndex < 0)
            directives.Insert(0, $"{directive} {string.Join(' ', sources)}");
        else
            directives[directiveIndex] += $" {string.Join(' ', sources)}";

        return string.Join("; ", directives) + ";";
    }
}
