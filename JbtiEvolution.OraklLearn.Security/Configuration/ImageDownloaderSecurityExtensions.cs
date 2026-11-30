using JbtiEvolution.OraklLearn.Security.Networking;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace JbtiEvolution.OraklLearn.Security.Configuration;

public static class ImageDownloaderSecurityExtensions
{
    public static IServiceCollection AddImageDownloaderSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        ImageDownloaderSettings settings = configuration
            .GetSection(ImageDownloaderSettings.SectionName)
            .Get<ImageDownloaderSettings>() ?? new ImageDownloaderSettings();

        ImageDownloader.Configure(settings);

        services.AddSingleton(settings);
        services.AddOptions<ImageDownloaderSettings>()
            .Bind(configuration.GetSection(ImageDownloaderSettings.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        return services;
    }
}
