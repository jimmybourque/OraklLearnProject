using System.Text.RegularExpressions;

namespace OraklLearnCli.Azure;

/// <summary>
/// Collects only the values Azure cannot create. The section and question order
/// mirrors the existing ol global configuration flow.
/// </summary>
internal static class ManualConfigurationPrompter
{
    public static ManualConfigurationValues Collect(
        ProvisioningConsole console,
        ProvisioningRequest request,
        AzureProvisionedValues azure,
        SavedUserInputs savedInputs,
        EntraApplicationValues entraApplications,
        OraklLearnCliSettings settings,
        string repositoryRoot)
    {
        var defaults = settings.RuntimeConfiguration;
        console.WriteSection("Global settings", "Azure resources and their secrets were generated automatically.");

        var publicDomain = console.ReadRequired(
            "Public domain",
            savedInputs.PublicDomain ?? "localhost",
            comment: "Provide the public DNS name, optionally followed by a port. Do not include a protocol or path.\nLeave blank to use localhost directly, without a reverse proxy.",
            acceptSilentDefault: HasValue(savedInputs.PublicDomain));
        var usesReverseProxy = !IsLocalhost(publicDomain);
        console.WriteSection("Azure AD", "Application registrations were configured by ol.");
        var tenantId = entraApplications.TenantId;
        var userAdminClientId = entraApplications.FrontendClientId;
        var userAdminAudience = entraApplications.FrontendAudience;
        var userAdminScope = entraApplications.FrontendScope;
        var userAdminSecret = entraApplications.FrontendClientSecret ?? console.ReadSecret(
            $"{entraApplications.FrontendDisplayName} > Client secret",
            savedInputs.AzureAdClientSecretUserAdmin,
            comment: $"The secret cannot be retrieved from Microsoft Entra ID. Enter the stored {entraApplications.FrontendDisplayName} secret value.");
        var catalogClientId = entraApplications.CatalogClientId;
        var catalogAudience = entraApplications.CatalogAudience;
        var catalogScope = entraApplications.CatalogScope;
        console.WriteSection("Security", "These values cannot be derived from Azure resource metadata.");
        var corsAllowedOriginUserDefault = GetCorsOriginDefault(
            savedInputs.CorsAllowedOriginUser,
            defaults.CorsAllowedOriginUser,
            repositoryRoot,
            "orakllearn-web-user",
            usesReverseProxy,
            defaults.PublicUrlUserTemplate,
            publicDomain);
        var corsAllowedOriginAdminDefault = GetCorsOriginDefault(
            savedInputs.CorsAllowedOriginAdmin,
            defaults.CorsAllowedOriginAdmin,
            repositoryRoot,
            "orakllearn-web-admin",
            usesReverseProxy,
            defaults.PublicUrlAdminTemplate,
            publicDomain);
        var publicUrlUser = console.ReadRequired(
            "Endpoint > User Portal URL",
            GetPublicPortalUrlDefault(savedInputs.PublicUrlUser, defaults.PublicUrlUserTemplate, publicDomain, corsAllowedOriginUserDefault, usesReverseProxy),
            "Provide the URL used to access the User portal. The default follows the selected reverse-proxy or localhost mode.",
            acceptSilentDefault: HasValue(savedInputs.PublicUrlUser));
        var publicUrlAdmin = console.ReadRequired(
            "Endpoint > Admin Portal URL",
            GetPublicPortalUrlDefault(savedInputs.PublicUrlAdmin, defaults.PublicUrlAdminTemplate, publicDomain, corsAllowedOriginAdminDefault, usesReverseProxy),
            "Provide the URL used to access the Admin portal. The default follows the selected reverse-proxy or localhost mode.",
            acceptSilentDefault: HasValue(savedInputs.PublicUrlAdmin));
        var corsAllowedOriginUser = publicUrlUser;
        var corsAllowedOriginAdmin = publicUrlAdmin;

        console.WriteSection("Azure AD", "Catalog token claims.");
        var userIdentityClaim = console.ReadRequired(
            "Catalog user identity claim",
            savedInputs.AzureAdUserIdentityClaimCatalog ?? defaults.AzureAdUserIdentityClaimCatalog,
            "Inspect a decoded identity token.\nUse the claim that uniquely identifies the user.",
            acceptSilentDefault: HasValue(savedInputs.AzureAdUserIdentityClaimCatalog));
        var userDisplayNameClaim = console.ReadRequired(
            "Catalog user display-name claim",
            savedInputs.AzureUserDisplayNameClaimCatalog ?? defaults.AzureUserDisplayNameClaimCatalog,
            "Inspect a decoded identity token.\nUse the claim containing the user-facing display name.",
            acceptSilentDefault: HasValue(savedInputs.AzureUserDisplayNameClaimCatalog));

        console.WriteSection("Inference", "The OpenAI key is managed outside Azure Resource Manager.");
        var openAiApiKey = console.ReadSecret(
            "OpenAI API key",
            savedInputs.OpenAiApiKey,
            comment: "Create or retrieve the key from the approved OpenAI resource.\nStore it as a secret.");

        return new ManualConfigurationValues(
            publicDomain,
            publicUrlUser,
            publicUrlAdmin,
            tenantId,
            userAdminClientId,
            userAdminAudience,
            userAdminScope,
            userAdminSecret,
            catalogClientId,
            catalogAudience,
            catalogScope,
            userIdentityClaim,
            userDisplayNameClaim,
            corsAllowedOriginUser,
            corsAllowedOriginAdmin,
            openAiApiKey,
            defaults.AzureAdInstance,
            BuildCallbackUri(publicUrlUser),
            BuildCallbackUri(publicUrlAdmin),
            defaults.CatalogBaseUrl,
            BuildPortalUrl(publicUrlUser, "/docs/index.html"),
            BuildPortalUrl(publicUrlUser, "/docs/index.html"),
            GetPortalOrigin(publicUrlAdmin));
    }

    private static string GetPublicPortalUrlDefault(
        string? savedPublicUrl,
        string publicUrlTemplate,
        string publicDomain,
        string corsOrigin,
        bool usesReverseProxy)
    {
        if (!usesReverseProxy)
        {
            return corsOrigin;
        }

        return !string.IsNullOrWhiteSpace(savedPublicUrl)
            ? savedPublicUrl
            : OraklLearnCliSettings.ResolvePublicDomainTemplate(publicUrlTemplate, publicDomain);
    }

    private static bool HasValue(string? value) => !string.IsNullOrWhiteSpace(value);

    private static bool IsLocalhost(string domain) =>
        string.Equals(domain.Trim(), "localhost", StringComparison.OrdinalIgnoreCase);

    private static string BuildCallbackUri(string publicPortalUrl)
    {
        return BuildPortalUrl(publicPortalUrl, "/signin-oidc");
    }

    private static string BuildPortalUrl(string publicPortalUrl, string absolutePath)
    {
        return new Uri(new Uri(GetPortalOrigin(publicPortalUrl)), absolutePath).AbsoluteUri;
    }

    private static string GetPortalOrigin(string publicPortalUrl)
    {
        if (!Uri.TryCreate(publicPortalUrl, UriKind.Absolute, out var publicUri))
        {
            throw new InvalidOperationException($"The public portal URL '{publicPortalUrl}' must be an absolute URL.");
        }

        return publicUri.GetLeftPart(UriPartial.Authority);
    }

    private static string GetCorsOriginDefault(
        string? savedOrigin,
        string configuredDefault,
        string repositoryRoot,
        string serviceName,
        bool usesReverseProxy,
        string publicUrlTemplate,
        string publicDomain)
    {
        if (HasValue(savedOrigin))
        {
            return savedOrigin!;
        }

        if (usesReverseProxy)
        {
            return OraklLearnCliSettings.ResolvePublicDomainTemplate(publicUrlTemplate, publicDomain);
        }

        var exposedPort = GetDockerExposedPort(repositoryRoot, serviceName);
        return exposedPort is null ? configuredDefault : $"http://localhost:{exposedPort}";
    }

    private static int? GetDockerExposedPort(string repositoryRoot, string serviceName)
    {
        var composePath = Path.Combine(
            TemplateDirectoryLocator.Get(repositoryRoot, "templates-docker-compose"),
            "docker-compose.yml");
        if (!File.Exists(composePath))
        {
            return null;
        }

        var compose = File.ReadAllText(composePath);
        var servicePattern = $@"(?ms)^  {Regex.Escape(serviceName)}:\s*(?<content>.*?)(?=^  \S[^\r\n]*:\s*$|\z)";
        var service = Regex.Match(compose, servicePattern);
        if (!service.Success)
        {
            return null;
        }

        var port = Regex.Match(
            service.Groups["content"].Value,
            "(?m)^\\s*-\\s*[\\\"']?(?<hostPort>\\d+):\\d+(?:/[a-z]+)?[\\\"']?\\s*$");
        return port.Success && int.TryParse(port.Groups["hostPort"].Value, out var hostPort)
            ? hostPort
            : null;
    }
}
