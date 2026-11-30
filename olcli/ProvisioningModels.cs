namespace OraklLearnCli.Azure;

internal sealed record ProvisioningRequest(
    string SubscriptionId,
    string ResourceGroupName,
    string Region,
    string ServiceBusNamespaceName,
    string StorageAccountName,
    string OutputSubdirectory);

internal sealed record AzureProvisionedValues(
    string StorageAccountKey,
    string StorageBlobOrigin,
    string ApplicationInsightsConnectionString,
    string ApplicationInsightsWorkspaceId,
    string ApplicationInsightsResourceId,
    string ApplicationInsightsWorkspaceResourceId,
    IReadOnlyDictionary<string, string> ServiceBusConnectionStrings);

internal sealed record ApplicationInsightsProvisionedValues(
    string ConnectionString,
    string WorkspaceId,
    string ResourceId,
    string WorkspaceResourceId);

internal sealed record ManualConfigurationValues(
    string PublicDomain,
    string PublicUrlUser,
    string PublicUrlAdmin,
    string AzureAdTenantId,
    string AzureAdClientIdUserAdmin,
    string AzureAdAudienceUserAdmin,
    string AzureAdScopeUserAdmin,
    string AzureAdClientSecretUserAdmin,
    string AzureAdClientIdCatalog,
    string AzureAdAudienceCatalog,
    string AzureAdScopeCatalog,
    string AzureAdUserIdentityClaimCatalog,
    string AzureUserDisplayNameClaimCatalog,
    string CorsAllowedOriginUser,
    string CorsAllowedOriginAdmin,
    string OpenAiApiKey,
    string AzureAdInstance,
    string UserCallbackPath,
    string AdminCallbackPath,
    string CatalogBaseUrl,
    string AdminLogoutRedirectUrl,
    string UserLogoutRedirectUrl,
    string UserAdminPortalUrl);
