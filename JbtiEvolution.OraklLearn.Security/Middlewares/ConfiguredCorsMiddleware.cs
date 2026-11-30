using JbtiEvolution.OraklLearn.Security.Configuration;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace JbtiEvolution.OraklLearn.Security.Middlewares;

/// <summary>
/// Applies a strict, configuration-driven CORS policy to browser requests.
/// </summary>
public sealed class ConfiguredCorsMiddleware
{
    private readonly RequestDelegate _next;
    private readonly CorsSettings _settings;

    public ConfiguredCorsMiddleware(RequestDelegate next, IOptions<CorsSettings> settings)
    {
        _next = next;
        _settings = settings.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var origin = context.Request.Headers.Origin.ToString();

        if (string.IsNullOrWhiteSpace(origin) || !_settings.AllowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        context.Response.Headers.Append("Vary", "Origin");
        context.Response.Headers["Access-Control-Allow-Origin"] = origin;

        if (_settings.AllowCredentials)
            context.Response.Headers["Access-Control-Allow-Credentials"] = "true";

        if (HttpMethods.IsOptions(context.Request.Method))
        {
            context.Response.Headers["Access-Control-Allow-Methods"] = string.Join(", ", _settings.AllowedMethods);
            context.Response.Headers["Access-Control-Allow-Headers"] = string.Join(", ", _settings.AllowedHeaders);
            context.Response.StatusCode = StatusCodes.Status204NoContent;
            return;
        }

        await _next(context);
    }
}
