using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
namespace JbtiEvolution.OraklLearn.Security.Configuration;

public static class SecuritySettingsExtensions
{
    public static IServiceCollection AddSecuritySettings(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddImageDownloaderSecurity(configuration);
        services.Configure<SecurityHeadersSettings>(configuration.GetSection(SecurityHeadersSettings.SectionName));

        return services;
    }
}
