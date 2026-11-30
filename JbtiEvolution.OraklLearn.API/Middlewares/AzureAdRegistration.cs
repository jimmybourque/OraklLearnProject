using JbtiEvolution.OraklLearn.Security.Configuration;
using JbtiEvolution.OraklLearn.Security.Middlewares;

namespace JbtiEvolution.OraklLearn.API.Middlewares;

public static class AzureAdRegistration
{
    public static void AddAzureAdAuthentication(this WebApplicationBuilder builder, IConfigurationSection roleSettings)
    {
        AzureAdRegistrationService.AddAzureAdAuthentication(builder, new AzureAdRegistrationService.Options(
            ApplicationName: "JbtiEvolution.OraklLearn.api",
            CookieName: "OraklLearn.API",
            LegacyPortalCallbackPath: Constants.IndexHtml,
            ConfigureRoles: (services, settings) => services.AddRequiredApplicationRole(roleSettings),
            TokenCacheDefaultExpiration: TimeSpan.FromDays(14)));
    }
}
