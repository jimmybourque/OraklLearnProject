using System.Text.Json;

namespace OraklLearnCli.Azure;

/// <summary>
/// Reads the provisioning defaults that are intentionally kept outside the
/// executable so operators can adapt generated configuration without code changes.
/// </summary>
internal sealed class OraklLearnCliSettings
{
    private const string PublicDomainToken = "{PublicDomain}";

    public RuntimeConfigurationDefaults RuntimeConfiguration { get; init; } = null!;

    public LocalJsonConfigurationDefaults LocalJsonConfiguration { get; init; } = null!;

    public InitialAdministratorDefaults InitialAdministrator { get; init; } = null!;

    public static OraklLearnCliSettings Load()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
        {
            throw new InvalidOperationException($"Required configuration file '{path}' was not found.");
        }

        try
        {
            var settings = JsonSerializer.Deserialize<OraklLearnCliSettings>(
                File.ReadAllText(path),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw new InvalidOperationException($"Configuration file '{path}' is empty.");
            settings.Validate(path);
            return settings;
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"Unable to read configuration file '{path}'.", exception);
        }
    }

    public static string ResolvePublicDomainTemplate(string template, string publicDomain) =>
        template.Replace(PublicDomainToken, publicDomain, StringComparison.Ordinal);

    private void Validate(string path)
    {
        ArgumentNullException.ThrowIfNull(RuntimeConfiguration);
        ArgumentNullException.ThrowIfNull(LocalJsonConfiguration);
        ArgumentNullException.ThrowIfNull(InitialAdministrator);

        ValidateRequiredValues(
            path,
            ("RuntimeConfiguration:AzureAdInstance", RuntimeConfiguration.AzureAdInstance),
            ("RuntimeConfiguration:PublicUrlUserTemplate", RuntimeConfiguration.PublicUrlUserTemplate),
            ("RuntimeConfiguration:PublicUrlAdminTemplate", RuntimeConfiguration.PublicUrlAdminTemplate),
            ("RuntimeConfiguration:UserCallbackPathTemplate", RuntimeConfiguration.UserCallbackPathTemplate),
            ("RuntimeConfiguration:AdminCallbackPathTemplate", RuntimeConfiguration.AdminCallbackPathTemplate),
            ("RuntimeConfiguration:CatalogBaseUrl", RuntimeConfiguration.CatalogBaseUrl),
            ("RuntimeConfiguration:AdminLogoutRedirectUrlTemplate", RuntimeConfiguration.AdminLogoutRedirectUrlTemplate),
            ("RuntimeConfiguration:UserLogoutRedirectUrlTemplate", RuntimeConfiguration.UserLogoutRedirectUrlTemplate),
            ("RuntimeConfiguration:UserAdminPortalUrlTemplate", RuntimeConfiguration.UserAdminPortalUrlTemplate),
            ("RuntimeConfiguration:CorsAllowedOriginUser", RuntimeConfiguration.CorsAllowedOriginUser),
            ("RuntimeConfiguration:CorsAllowedOriginAdmin", RuntimeConfiguration.CorsAllowedOriginAdmin),
            ("RuntimeConfiguration:AzureAdUserIdentityClaimCatalog", RuntimeConfiguration.AzureAdUserIdentityClaimCatalog),
            ("RuntimeConfiguration:AzureUserDisplayNameClaimCatalog", RuntimeConfiguration.AzureUserDisplayNameClaimCatalog),
            ("LocalJsonConfiguration:CatalogBaseUrl", LocalJsonConfiguration.CatalogBaseUrl),
            ("LocalJsonConfiguration:AdminLogoutRedirectUrl", LocalJsonConfiguration.AdminLogoutRedirectUrl),
            ("LocalJsonConfiguration:UserAdminPortalUrl", LocalJsonConfiguration.UserAdminPortalUrl),
            ("LocalJsonConfiguration:UserLogoutRedirectUrl", LocalJsonConfiguration.UserLogoutRedirectUrl),
            ("LocalJsonConfiguration:AdminCallbackPath", LocalJsonConfiguration.AdminCallbackPath),
            ("LocalJsonConfiguration:UserCallbackPath", LocalJsonConfiguration.UserCallbackPath));

        if (InitialAdministrator.Credits < 0)
        {
            throw new InvalidOperationException($"Configuration file '{path}' contains a negative initial-administrator credit default.");
        }
    }

    private static void ValidateRequiredValues(string path, params (string Key, string? Value)[] values)
    {
        var missing = values
            .Where(entry => string.IsNullOrWhiteSpace(entry.Value))
            .Select(entry => entry.Key)
            .ToArray();

        if (missing.Length > 0)
        {
            throw new InvalidOperationException(
                $"Configuration file '{path}' is missing required values: {string.Join(", ", missing)}.");
        }
    }
}

internal sealed class RuntimeConfigurationDefaults
{
    public string AzureAdInstance { get; init; } = null!;
    public string PublicUrlUserTemplate { get; init; } = null!;
    public string PublicUrlAdminTemplate { get; init; } = null!;
    public string UserCallbackPathTemplate { get; init; } = null!;
    public string AdminCallbackPathTemplate { get; init; } = null!;
    public string CatalogBaseUrl { get; init; } = null!;
    public string AdminLogoutRedirectUrlTemplate { get; init; } = null!;
    public string UserLogoutRedirectUrlTemplate { get; init; } = null!;
    public string UserAdminPortalUrlTemplate { get; init; } = null!;
    public string CorsAllowedOriginUser { get; init; } = null!;
    public string CorsAllowedOriginAdmin { get; init; } = null!;
    public string GeneratorLogoUrl { get; init; } = null!;
    public string AzureAdUserIdentityClaimCatalog { get; init; } = null!;
    public string AzureUserDisplayNameClaimCatalog { get; init; } = null!;
}

internal sealed class LocalJsonConfigurationDefaults
{
    public string CatalogBaseUrl { get; init; } = null!;
    public string AdminLogoutRedirectUrl { get; init; } = null!;
    public string UserAdminPortalUrl { get; init; } = null!;
    public string UserLogoutRedirectUrl { get; init; } = null!;
    public string AdminCallbackPath { get; init; } = null!;
    public string UserCallbackPath { get; init; } = null!;
}

internal sealed class InitialAdministratorDefaults
{
    public int Credits { get; init; }
}

