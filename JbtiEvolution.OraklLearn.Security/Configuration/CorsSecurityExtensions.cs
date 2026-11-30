using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using JbtiEvolution.OraklLearn.Security.Middlewares;

namespace JbtiEvolution.OraklLearn.Security.Configuration;

public static class CorsSecurityExtensions
{
    public static IServiceCollection AddConfiguredCors(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CorsSettings>()
            .Bind(configuration.GetSection(CorsSettings.SectionName))
            .Validate(settings => settings.AllowedOrigins.All(IsValidOrigin),
                "Security:Cors:AllowedOrigins must contain absolute origins without paths.")
            .ValidateOnStart();

        return services;
    }

    public static IApplicationBuilder UseConfiguredCors(this IApplicationBuilder app)
        => app.UseMiddleware<ConfiguredCorsMiddleware>();

    private static bool IsValidOrigin(string origin)
    {
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
            !string.IsNullOrEmpty(uri.PathAndQuery.Trim('/')) ||
            !string.IsNullOrEmpty(uri.Fragment) ||
            !string.IsNullOrEmpty(uri.UserInfo))
        {
            return false;
        }

        return !string.IsNullOrWhiteSpace(uri.Host);
    }
}
