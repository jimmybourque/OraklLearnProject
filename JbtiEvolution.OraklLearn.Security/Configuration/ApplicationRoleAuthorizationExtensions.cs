using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;

namespace JbtiEvolution.OraklLearn.Security.Configuration;

public static class ApplicationRoleAuthorizationExtensions
{
    /// <summary>
    /// Requires the specified Entra app-role for every endpoint using the default
    /// [Authorize] policy. Optionally applies the same role to the fallback policy.
    /// </summary>
    public static IServiceCollection AddRequiredApplicationRole(
        this IServiceCollection services,
        IConfigurationSection roleSection,
        bool requireFallbackPolicy = false)
    {
        services.AddOptions<ApplicationRoleSettings>()
            .Bind(roleSection)
            .Validate(settings => !string.IsNullOrWhiteSpace(settings.DefaultRole),
                $"{ApplicationRoleSettings.SectionName}:DefaultRole must be defined.")
            .ValidateOnStart();

        services.AddAuthorization(options =>
        {
            var role = roleSection["DefaultRole"]
                ?? throw new InvalidOperationException(
                    $"{ApplicationRoleSettings.SectionName}:DefaultRole is required.");

            var policy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .RequireAssertion(context => HasRequiredRole(context.User, role))
                .Build();

            options.DefaultPolicy = policy;

            if (requireFallbackPolicy)
                options.FallbackPolicy = policy;
        });

        return services;
    }

    /// <summary>
    /// Accepts both representations used for Entra app roles. Depending on the
    /// token handler configuration, the <c>roles</c> JWT claim may remain named
    /// <c>roles</c> or be mapped to <see cref="ClaimTypes.Role"/>.
    /// </summary>
    private static bool HasRequiredRole(ClaimsPrincipal user, string requiredRole)
    {
        return user.Claims.Any(claim =>
            (string.Equals(claim.Type, "roles", StringComparison.Ordinal) ||
             string.Equals(claim.Type, ClaimTypes.Role, StringComparison.Ordinal)) &&
            string.Equals(claim.Value, requiredRole, StringComparison.Ordinal));
    }
}
