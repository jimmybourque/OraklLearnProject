using JbtiEvolution.OraklLearn.Security.Configuration;
using JbtiEvolution.OraklLearn.Security.Middlewares;

namespace JbtiEvolution.OraklLearn.AdminAPI.Middlewares;

public static class AzureAdRegistration
{
    public static void AddAzureAdAuthentication(this WebApplicationBuilder builder, IConfigurationSection roleSettings)
    {
        AzureAdRegistrationService.AddAzureAdAuthentication(builder, new AzureAdRegistrationService.Options(
            ApplicationName: "JbtiEvolution.OraklLearn.adminapi",
            CookieName: "OraklLearn.Admin",
            ConfigureRoles: (services, settings) => services.AddRequiredApplicationRole(roleSettings, requireFallbackPolicy: true),
            TokenCacheDefaultExpiration: TimeSpan.FromDays(14)));
    }
}
