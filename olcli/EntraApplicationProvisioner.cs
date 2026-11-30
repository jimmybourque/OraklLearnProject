using Azure.Core;
using Azure.Identity;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace OraklLearnCli.Azure;

/// <summary>
/// Configures the two single-tenant applications used by OraklLearn's OpenID
/// Connect and on-behalf-of flow. Microsoft Graph is used because ARM does not
/// manage Microsoft Entra application registrations.
/// </summary>
internal sealed class EntraApplicationProvisioner
{
    private const string UserAccessScope = "user_access";
    private const string EnterpriseApplicationPortalTag = "WindowsAzureActiveDirectoryIntegratedApp";
    private const string UserApplicationRole = "user.all";
    private const string AdministratorApplicationRole = "admin.all";
    private const int SecretRenewalLeadTimeDays = 90;
    private static readonly string[] MicrosoftGraphScope = ["https://graph.microsoft.com/.default"];

    private readonly TokenCredential _credential;
    private readonly ProvisioningConsole _console;
    private string? _graphAccessToken;

    public EntraApplicationProvisioner(TokenCredential credential, ProvisioningConsole console)
    {
        _credential = credential;
        _console = console;
    }

    public async Task<EntraApplicationValues> ProvisionAsync(
        EntraApplicationRegistrationOptions registrationOptions,
        string tenantId,
        SavedUserInputs savedInputs)
    {
        if (!Guid.TryParse(tenantId, out var tenant) || tenant == Guid.Empty)
        {
            throw new InvalidOperationException("The selected Azure subscription does not provide a valid Microsoft Entra tenant ID.");
        }

        var frontend = await FindApplicationByDisplayNameAsync(registrationOptions.FrontendDisplayName);
        var catalog = await FindApplicationByDisplayNameAsync(registrationOptions.CatalogDisplayName);
        if (frontend is not null && catalog is not null)
        {
            var values = await CreateReusedValuesAsync(tenantId, registrationOptions, frontend, catalog, savedInputs);
            await EnsureServicePrincipalsAsync(values);
            return values;
        }

        if (frontend is not null || catalog is not null)
        {
            throw new InvalidOperationException(
                $"Only one of '{registrationOptions.FrontendDisplayName}' and " +
                $"'{registrationOptions.CatalogDisplayName}' exists. Resolve this partial configuration before continuing.");
        }

        EntraApplicationRegistrationPrompter.ConfirmInitializationRights(_console, registrationOptions);
        return await InitializeAsync(tenantId, registrationOptions);
    }

    public async Task ConfigureFrontendRedirectUrisAsync(
        EntraApplicationValues applications,
        string userCallbackUri,
        string adminCallbackUri)
    {
        var frontend = await GetApplicationAsync(applications.FrontendObjectId);
        var redirectUris = GetStringArray(frontend, "web", "redirectUris");
        var requiredUris = new[] { userCallbackUri, adminCallbackUri };
        var missingUris = requiredUris
            .Where(uri => !redirectUris.Contains(uri, StringComparer.OrdinalIgnoreCase))
            .ToArray();
        if (missingUris.Length == 0)
        {
            _console.WriteSuccess($"OpenID Connect redirect URIs are already configured for {applications.FrontendDisplayName}.");
            return;
        }

        redirectUris.AddRange(missingUris);

        _console.WriteProgress($"Adding missing OpenID Connect redirect URIs for {applications.FrontendDisplayName}: {string.Join(", ", missingUris)}.");
        await SendGraphAsync(
            HttpMethod.Patch,
            $"applications/{applications.FrontendObjectId}",
            new { web = new { redirectUris = redirectUris.OrderBy(uri => uri, StringComparer.OrdinalIgnoreCase).ToArray() } });
        _console.WriteSuccess($"OpenID Connect redirect URIs were updated for {applications.FrontendDisplayName}.");
    }

    /// <summary>
    /// Makes the OraklLearn administrator an owner of both application
    /// registrations. The administrator is identified by their Entra user
    /// principal name (UPN), never by a display name.
    /// </summary>
    public async Task EnsureAdministratorOwnershipAsync(
        EntraApplicationValues applications,
        string administratorUserPrincipalName)
    {
        if (string.IsNullOrWhiteSpace(administratorUserPrincipalName))
        {
            throw new ArgumentException("Administrator user ID (UPN) is required.", nameof(administratorUserPrincipalName));
        }

        var administrator = await GetUserByUserPrincipalNameAsync(administratorUserPrincipalName.Trim());
        await EnsureApplicationOwnerAsync(
            applications.FrontendObjectId,
            applications.FrontendDisplayName,
            administrator);
        await EnsureApplicationOwnerAsync(
            applications.CatalogObjectId,
            applications.CatalogDisplayName,
            administrator);

        var frontendServicePrincipalId = await FindServicePrincipalIdAsync(applications.FrontendClientId)
            ?? throw new InvalidOperationException(
                $"The Enterprise application for '{applications.FrontendDisplayName}' was not found after provisioning.");
        var catalogServicePrincipalId = await FindServicePrincipalIdAsync(applications.CatalogClientId)
            ?? throw new InvalidOperationException(
                $"The Enterprise application for '{applications.CatalogDisplayName}' was not found after provisioning.");
        await EnsureServicePrincipalOwnerAsync(
            frontendServicePrincipalId,
            applications.FrontendDisplayName,
            administrator);
        await EnsureServicePrincipalOwnerAsync(
            catalogServicePrincipalId,
            applications.CatalogDisplayName,
            administrator);
        await EnsureFrontendAdministratorRoleAssignmentsAsync(
            applications.FrontendObjectId,
            frontendServicePrincipalId,
            applications.FrontendDisplayName,
            administrator);
    }

    private async Task<EntraApplicationValues> InitializeAsync(
        string tenantId,
        EntraApplicationRegistrationOptions registrationOptions)
    {
        _console.WriteProgress($"Creating Microsoft Entra application '{registrationOptions.CatalogDisplayName}'.");
        var catalog = await CreateApplicationAsync(registrationOptions.CatalogDisplayName);
        var catalogScopeId = Guid.NewGuid();
        await ConfigureCatalogApiAsync(catalog, catalogScopeId, frontendClientId: null);

        _console.WriteProgress($"Creating Microsoft Entra application '{registrationOptions.FrontendDisplayName}'.");
        var frontend = await CreateApplicationAsync(registrationOptions.FrontendDisplayName);
        var frontendScopeId = Guid.NewGuid();
        await ConfigureFrontendApiAsync(frontend, frontendScopeId, catalog, catalogScopeId);
        await ConfigureCatalogApiAsync(catalog, catalogScopeId, frontend.ClientId);

        var (frontendServicePrincipal, catalogServicePrincipal) = await EnsureServicePrincipalsAsync(
            frontend.ClientId,
            catalog.ClientId);
        await GrantCatalogDelegatedPermissionAsync(
            frontendServicePrincipal,
            catalogServicePrincipal,
            UserAccessScope);

        _console.WriteProgress($"Creating the {registrationOptions.FrontendDisplayName} client secret.");
        var frontendSecret = await AddClientSecretAsync(frontend.ObjectId);

        return new EntraApplicationValues(
            tenantId,
            registrationOptions.Prefix,
            frontend.ObjectId,
            frontend.ClientId,
            catalog.ObjectId,
            catalog.ClientId,
            FrontendClientSecret: frontendSecret.Value,
            FrontendClientSecretKeyId: frontendSecret.KeyId,
            WasInitialized: true);
    }

    private async Task<EntraApplicationValues> CreateReusedValuesAsync(
        string tenantId,
        EntraApplicationRegistrationOptions registrationOptions,
        GraphApplication frontend,
        GraphApplication catalog,
        SavedUserInputs savedInputs)
    {
        ValidateReusedApplication(frontend, isFrontend: true);
        ValidateReusedApplication(catalog, isFrontend: false);
        ValidateOnBehalfOfConfiguration(frontend, catalog);
        _console.WriteProgress($"Reusing Microsoft Entra applications '{registrationOptions.FrontendDisplayName}' and '{registrationOptions.CatalogDisplayName}'.");
        var frontendSecret = await EnsureFrontendClientSecretAsync(tenantId, frontend, savedInputs);

        return new EntraApplicationValues(
            tenantId,
            registrationOptions.Prefix,
            frontend.ObjectId,
            frontend.ClientId,
            catalog.ObjectId,
            catalog.ClientId,
            FrontendClientSecret: frontendSecret.Value,
            FrontendClientSecretKeyId: frontendSecret.KeyId,
            WasInitialized: false);
    }

    private async Task<GraphApplication> CreateApplicationAsync(string displayName)
    {
        var existing = await FindApplicationByDisplayNameAsync(displayName);
        if (existing is not null)
        {
            throw new InvalidOperationException(
                $"A Microsoft Entra application named '{displayName}' already exists. Restart provisioning so OraklLearn can automatically detect the complete pair.");
        }

        var created = await SendGraphAsync(
            HttpMethod.Post,
            "applications",
            new { displayName, signInAudience = "AzureADMyOrg" });
        return ToGraphApplication(created);
    }

    private async Task ConfigureFrontendApiAsync(
        GraphApplication frontend,
        Guid frontendScopeId,
        GraphApplication catalog,
        Guid catalogScopeId)
    {
        _console.WriteProgress($"Configuring {frontend.DisplayName} API URI, scopes, app roles, and catalog permission.");
        await SendGraphAsync(
            HttpMethod.Patch,
            $"applications/{frontend.ObjectId}",
            new
            {
                identifierUris = new[] { $"api://{frontend.ClientId}" },
                api = new
                {
                    requestedAccessTokenVersion = 2,
                    oauth2PermissionScopes = new[] { CreateScope(frontendScopeId, "Access OraklLearn Frontend") },
                },
                appRoles = new[]
                {
                    CreateAppRole(UserApplicationRole, "OraklLearn user"),
                    CreateAppRole(AdministratorApplicationRole, "OraklLearn administrator"),
                },
                requiredResourceAccess = new[]
                {
                    new
                    {
                        resourceAppId = catalog.ClientId,
                        resourceAccess = new[]
                        {
                            new { id = catalogScopeId, type = "Scope" },
                        },
                    },
                },
            });
    }

    private async Task ConfigureCatalogApiAsync(
        GraphApplication catalog,
        Guid catalogScopeId,
        string? frontendClientId)
    {
        _console.WriteProgress($"Configuring {catalog.DisplayName} API URI and delegated scope.");
        await SendGraphAsync(
            HttpMethod.Patch,
            $"applications/{catalog.ObjectId}",
            new
            {
                identifierUris = new[] { $"api://{catalog.ClientId}" },
                api = new
                {
                    requestedAccessTokenVersion = 2,
                    oauth2PermissionScopes = new[] { CreateScope(catalogScopeId, "Access OraklLearn Catalog") },
                    knownClientApplications = frontendClientId is null ? [] : new[] { frontendClientId },
                    preAuthorizedApplications = frontendClientId is null
                        ? []
                        : new[]
                        {
                            new
                            {
                                appId = frontendClientId,
                                delegatedPermissionIds = new[] { catalogScopeId },
                            },
                        },
                },
            });
    }

    private static object CreateScope(Guid id, string displayName) => new
    {
        id,
        type = "User",
        value = UserAccessScope,
        isEnabled = true,
        adminConsentDisplayName = displayName,
        adminConsentDescription = $"Allows the application to access {displayName.Replace("Access ", string.Empty)} on behalf of the signed-in user.",
        userConsentDisplayName = displayName,
        userConsentDescription = $"Allows the application to access {displayName.Replace("Access ", string.Empty)} on your behalf.",
    };

    private static object CreateAppRole(string value, string description) => new
    {
        id = Guid.NewGuid(),
        allowedMemberTypes = new[] { "User" },
        description,
        displayName = value,
        isEnabled = true,
        value,
    };

    private async Task<string> EnsureServicePrincipalAsync(string applicationClientId)
    {
        var existing = await FindServicePrincipalIdAsync(applicationClientId);
        if (existing is not null)
        {
            return existing;
        }

        _console.WriteProgress($"Creating Microsoft Entra service principal for '{applicationClientId}'.");
        var created = await SendGraphAsync(
            HttpMethod.Post,
            "servicePrincipals",
            new
            {
                appId = applicationClientId,
                tags = new[] { EnterpriseApplicationPortalTag },
            });
        return GetRequiredString(created, "id");
    }

    /// <summary>
    /// Ensures that the tenant-local service principals exist for both OraklLearn
    /// registrations. In the Entra portal these are the Enterprise
    /// applications, while the application objects appear under App
    /// registrations.
    /// </summary>
    private async Task EnsureServicePrincipalsAsync(EntraApplicationValues applications)
    {
        await EnsureServicePrincipalsAsync(
            applications.FrontendClientId,
            applications.CatalogClientId);
    }

    private async Task<(string FrontendServicePrincipalId, string CatalogServicePrincipalId)> EnsureServicePrincipalsAsync(
        string frontendClientId,
        string catalogClientId)
    {
        var frontendServicePrincipal = await EnsureServicePrincipalAsync(frontendClientId);
        var catalogServicePrincipal = await EnsureServicePrincipalAsync(catalogClientId);
        return (frontendServicePrincipal, catalogServicePrincipal);
    }

    private async Task GrantCatalogDelegatedPermissionAsync(
        string frontendServicePrincipalId,
        string catalogServicePrincipalId,
        string scope)
    {
        _console.WriteProgress("Granting delegated access between the OraklLearn applications for the on-behalf-of flow.");
        await SendGraphAsync(
            HttpMethod.Post,
            "oauth2PermissionGrants",
            new
            {
                clientId = frontendServicePrincipalId,
                consentType = "AllPrincipals",
                resourceId = catalogServicePrincipalId,
                scope,
            });
    }

    private async Task<FrontendClientSecret> EnsureFrontendClientSecretAsync(
        string tenantId,
        GraphApplication frontend,
        SavedUserInputs savedInputs)
    {
        var keyId = savedInputs.AzureAdClientSecretUserAdminKeyId;
        var secret = savedInputs.AzureAdClientSecretUserAdmin;
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(keyId))
        {
            return await RenewFrontendClientSecretAsync(
                frontend,
                "no tracked client secret is available in the saved configuration");
        }

        var application = await SendGraphAsync(
            HttpMethod.Get,
            $"applications/{frontend.ObjectId}?$select=passwordCredentials");
        var passwordCredentials = GetArray(application, "passwordCredentials");
        await RemoveExpiredClientSecretsAsync(frontend, passwordCredentials);
        var credential = passwordCredentials
            .FirstOrDefault(candidate => string.Equals(
                GetOptionalString(candidate, "keyId"),
                keyId,
                StringComparison.OrdinalIgnoreCase));
        if (credential.ValueKind == JsonValueKind.Undefined ||
            !DateTimeOffset.TryParse(GetOptionalString(credential, "endDateTime"), out var expiresAt))
        {
            return await RenewFrontendClientSecretAsync(frontend, "the tracked client secret no longer exists in Microsoft Entra ID");
        }

        if (expiresAt <= DateTimeOffset.UtcNow)
        {
            return await RenewFrontendClientSecretAsync(frontend, "the tracked client secret has expired and was removed");
        }

        var renewalDeadline = DateTimeOffset.UtcNow.AddDays(SecretRenewalLeadTimeDays);
        if (expiresAt <= renewalDeadline)
        {
            return await RenewFrontendClientSecretAsync(
                frontend,
                $"the tracked client secret expires on {expiresAt:yyyy-MM-dd} (within {SecretRenewalLeadTimeDays} days)");
        }

        if (!await IsClientSecretValidAsync(tenantId, frontend.ClientId, secret))
        {
            return await RenewFrontendClientSecretAsync(frontend, "the saved client secret is invalid or inactive");
        }

        _console.WriteSuccess($"The client secret for '{frontend.DisplayName}' is valid and expires on {expiresAt:yyyy-MM-dd}.");
        return new FrontendClientSecret(secret, keyId);
    }

    private async Task RemoveExpiredClientSecretsAsync(
        GraphApplication frontend,
        IReadOnlyList<JsonElement> passwordCredentials)
    {
        var expiredKeyIds = passwordCredentials
            .Select(credential => new
            {
                KeyId = GetOptionalString(credential, "keyId"),
                EndDateTime = GetOptionalString(credential, "endDateTime"),
            })
            .Where(credential =>
                !string.IsNullOrWhiteSpace(credential.KeyId) &&
                DateTimeOffset.TryParse(credential.EndDateTime, out var expiresAt) &&
                expiresAt <= DateTimeOffset.UtcNow)
            .Select(credential => credential.KeyId!)
            .ToArray();

        foreach (var expiredKeyId in expiredKeyIds)
        {
            _console.WriteProgress($"Removing an expired client secret from '{frontend.DisplayName}'.");
            await SendGraphAsync(
                HttpMethod.Post,
                $"applications/{frontend.ObjectId}/removePassword",
                new { passwordCredential = new { keyId = expiredKeyId } });
        }

        if (expiredKeyIds.Length > 0)
        {
            _console.WriteSuccess($"Removed {expiredKeyIds.Length} expired client secret(s) from '{frontend.DisplayName}'.");
        }
    }

    private async Task<FrontendClientSecret> RenewFrontendClientSecretAsync(
        GraphApplication frontend,
        string reason)
    {
        _console.WriteProgress($"Creating a replacement client secret for '{frontend.DisplayName}' because {reason}.");
        var replacement = await AddClientSecretAsync(frontend.ObjectId);
        _console.WriteSuccess($"Created a replacement client secret for '{frontend.DisplayName}'. The previous secret was retained until its own expiry.");
        return replacement;
    }

    private static async Task<bool> IsClientSecretValidAsync(string tenantId, string clientId, string secret)
    {
        try
        {
            var credential = new ClientSecretCredential(tenantId, clientId, secret);
            await credential.GetTokenAsync(
                new TokenRequestContext(MicrosoftGraphScope),
                CancellationToken.None);
            return true;
        }
        catch (AuthenticationFailedException exception) when (IsInvalidClientSecret(exception))
        {
            return false;
        }
    }

    private static bool IsInvalidClientSecret(AuthenticationFailedException exception) =>
        exception.Message.Contains("AADSTS7000215", StringComparison.OrdinalIgnoreCase) ||
        exception.Message.Contains("AADSTS7000222", StringComparison.OrdinalIgnoreCase) ||
        exception.Message.Contains("AADSTS7000218", StringComparison.OrdinalIgnoreCase);

    private async Task<FrontendClientSecret> AddClientSecretAsync(string applicationObjectId)
    {
        var result = await SendGraphAsync(
            HttpMethod.Post,
            $"applications/{applicationObjectId}/addPassword",
            new { passwordCredential = new { displayName = "ol" } });
        return new FrontendClientSecret(
            GetRequiredString(result, "secretText"),
            GetRequiredString(result, "keyId"));
    }

    private async Task<GraphApplication?> FindApplicationByDisplayNameAsync(string displayName)
    {
        var result = await SendGraphAsync(
            HttpMethod.Get,
            $"applications?$filter=displayName%20eq%20'{Uri.EscapeDataString(displayName)}'&$select=id,appId,displayName,identifierUris,api,appRoles,requiredResourceAccess");
        var items = result.GetProperty("value").EnumerateArray().ToArray();
        return items.Length switch
        {
            0 => null,
            1 => ToGraphApplication(items[0]),
            _ => throw new InvalidOperationException($"More than one Microsoft Entra application named '{displayName}' exists."),
        };
    }

    private async Task<JsonElement> GetApplicationAsync(string objectId) =>
        await SendGraphAsync(HttpMethod.Get, $"applications/{objectId}?$select=web");

    private async Task<string?> FindServicePrincipalIdAsync(string applicationClientId)
    {
        var result = await SendGraphAsync(
            HttpMethod.Get,
            $"servicePrincipals?$filter=appId%20eq%20'{applicationClientId}'&$select=id");
        var items = result.GetProperty("value").EnumerateArray().ToArray();
        return items.Length switch
        {
            0 => null,
            1 => GetRequiredString(items[0], "id"),
            _ => throw new InvalidOperationException($"More than one service principal has app ID '{applicationClientId}'."),
        };
    }

    private async Task<GraphDirectoryUser> GetUserByUserPrincipalNameAsync(string userPrincipalName)
    {
        var user = await SendGraphAsync(
            HttpMethod.Get,
            $"users/{Uri.EscapeDataString(userPrincipalName)}?$select=id,userPrincipalName");
        return new GraphDirectoryUser(
            GetRequiredString(user, "id"),
            GetRequiredString(user, "userPrincipalName"));
    }

    private async Task EnsureApplicationOwnerAsync(
        string applicationObjectId,
        string applicationDisplayName,
        GraphDirectoryUser administrator)
        => await EnsureDirectoryObjectOwnerAsync(
            $"applications/{applicationObjectId}",
            $"app registration {applicationDisplayName}",
            administrator);

    private async Task EnsureServicePrincipalOwnerAsync(
        string servicePrincipalObjectId,
        string applicationDisplayName,
        GraphDirectoryUser administrator)
        => await EnsureDirectoryObjectOwnerAsync(
            $"servicePrincipals/{servicePrincipalObjectId}",
            $"Enterprise application {applicationDisplayName}",
            administrator);

    private async Task EnsureFrontendAdministratorRoleAssignmentsAsync(
        string frontendApplicationObjectId,
        string frontendServicePrincipalObjectId,
        string frontendDisplayName,
        GraphDirectoryUser administrator)
    {
        var application = await SendGraphAsync(
            HttpMethod.Get,
            $"applications/{frontendApplicationObjectId}?$select=appRoles");
        var requiredRoles = new[] { UserApplicationRole, AdministratorApplicationRole };
        var roleIds = GetArray(application, "appRoles")
            .Select(role => new
            {
                Value = GetOptionalString(role, "value"),
                Id = GetOptionalString(role, "id"),
            })
            .Where(role => !string.IsNullOrWhiteSpace(role.Value) && !string.IsNullOrWhiteSpace(role.Id))
            .Where(role => requiredRoles.Contains(role.Value!, StringComparer.OrdinalIgnoreCase))
            .ToDictionary(role => role.Value!, role => role.Id!, StringComparer.OrdinalIgnoreCase);
        var missingRoles = requiredRoles.Where(role => !roleIds.ContainsKey(role)).ToArray();
        if (missingRoles.Length > 0)
        {
            throw new InvalidOperationException(
                $"App registration '{frontendDisplayName}' does not define the required app role(s): {string.Join(", ", missingRoles)}.");
        }

        var existingAssignments = await SendGraphAsync(
            HttpMethod.Get,
            $"users/{administrator.ObjectId}/appRoleAssignments?$filter=resourceId%20eq%20{frontendServicePrincipalObjectId}&$select=resourceId,appRoleId");
        var assignedRoleIds = existingAssignments.GetProperty("value").EnumerateArray()
            .Where(assignment => string.Equals(
                GetOptionalString(assignment, "resourceId"),
                frontendServicePrincipalObjectId,
                StringComparison.OrdinalIgnoreCase))
            .Select(assignment => GetOptionalString(assignment, "appRoleId"))
            .Where(roleId => !string.IsNullOrWhiteSpace(roleId))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var role in requiredRoles)
        {
            var roleId = roleIds[role];
            if (assignedRoleIds.Contains(roleId))
            {
                _console.WriteSuccess($"'{administrator.UserPrincipalName}' already has the {role} role in {frontendDisplayName}.");
                continue;
            }

            _console.WriteProgress($"Assigning the {role} role in {frontendDisplayName} to '{administrator.UserPrincipalName}'.");
            await SendGraphAsync(
                HttpMethod.Post,
                $"users/{administrator.ObjectId}/appRoleAssignments",
                new
                {
                    principalId = administrator.ObjectId,
                    resourceId = frontendServicePrincipalObjectId,
                    appRoleId = roleId,
                });
            _console.WriteSuccess($"Assigned the {role} role in {frontendDisplayName} to '{administrator.UserPrincipalName}'.");
        }
    }

    private async Task EnsureDirectoryObjectOwnerAsync(
        string directoryObjectPath,
        string directoryObjectDisplayName,
        GraphDirectoryUser administrator)
    {
        var owners = await SendGraphAsync(
            HttpMethod.Get,
            $"{directoryObjectPath}/owners?$select=id");
        var alreadyOwner = owners.GetProperty("value").EnumerateArray()
            .Select(owner => GetOptionalString(owner, "id"))
            .Any(id => string.Equals(id, administrator.ObjectId, StringComparison.OrdinalIgnoreCase));
        if (alreadyOwner)
        {
            _console.WriteSuccess($"'{administrator.UserPrincipalName}' is already an owner of {directoryObjectDisplayName}.");
            return;
        }

        _console.WriteProgress($"Adding '{administrator.UserPrincipalName}' as an owner of {directoryObjectDisplayName}.");
        await SendGraphAsync(
            HttpMethod.Post,
            $"{directoryObjectPath}/owners/$ref",
            new Dictionary<string, string>
            {
                ["@odata.id"] = $"https://graph.microsoft.com/v1.0/directoryObjects/{administrator.ObjectId}",
            });
        _console.WriteSuccess($"Added '{administrator.UserPrincipalName}' as an owner of {directoryObjectDisplayName}.");
    }

    private void ValidateReusedApplication(GraphApplication application, bool isFrontend)
    {
        var applicationIdUri = $"api://{application.ClientId}";
        if (!GetStringArray(application.Document, "identifierUris").Contains(applicationIdUri, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"'{application.DisplayName}' must expose the Application ID URI '{applicationIdUri}'.");
        }

        var scopes = GetArray(application.Document, "api", "oauth2PermissionScopes");
        if (!scopes.Any(scope => string.Equals(GetOptionalString(scope, "value"), UserAccessScope, StringComparison.Ordinal)))
        {
            throw new InvalidOperationException(
                $"'{application.DisplayName}' must expose the delegated scope '{UserAccessScope}'.");
        }

        if (!isFrontend)
        {
            return;
        }

        var roles = GetArray(application.Document, "appRoles");
        foreach (var expectedRole in new[] { UserApplicationRole, AdministratorApplicationRole })
        {
            if (!roles.Any(role => string.Equals(GetOptionalString(role, "value"), expectedRole, StringComparison.Ordinal)))
            {
                throw new InvalidOperationException(
                    $"{application.DisplayName} must define the '{expectedRole}' app role.");
            }
        }
    }

    private static void ValidateOnBehalfOfConfiguration(
        GraphApplication frontend,
        GraphApplication catalog)
    {
        var catalogScope = GetArray(catalog.Document, "api", "oauth2PermissionScopes")
            .First(scope => string.Equals(GetOptionalString(scope, "value"), UserAccessScope, StringComparison.Ordinal));
        var catalogScopeId = GetRequiredString(catalogScope, "id");

        var frontendRequestsCatalog = GetArray(frontend.Document, "requiredResourceAccess")
            .Where(resource => string.Equals(GetOptionalString(resource, "resourceAppId"), catalog.ClientId, StringComparison.OrdinalIgnoreCase))
            .SelectMany(resource => GetArray(resource, "resourceAccess"))
            .Any(access =>
                string.Equals(GetOptionalString(access, "id"), catalogScopeId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(GetOptionalString(access, "type"), "Scope", StringComparison.Ordinal));
        if (!frontendRequestsCatalog)
        {
            throw new InvalidOperationException(
                $"{frontend.DisplayName} must request the {catalog.DisplayName} user_access delegated permission for on-behalf-of flow.");
        }

        var catalogPreauthorizesFrontend = GetArray(catalog.Document, "api", "preAuthorizedApplications")
            .Where(application => string.Equals(GetOptionalString(application, "appId"), frontend.ClientId, StringComparison.OrdinalIgnoreCase))
            .SelectMany(application => GetArray(application, "delegatedPermissionIds"))
            .Any(permissionId => string.Equals(permissionId.GetString(), catalogScopeId, StringComparison.OrdinalIgnoreCase));
        if (!catalogPreauthorizesFrontend)
        {
            throw new InvalidOperationException(
                $"{catalog.DisplayName} must preauthorize {frontend.DisplayName} for the user_access delegated permission.");
        }
    }

    private async Task<JsonElement> SendGraphAsync(HttpMethod method, string path, object? body = null)
    {
        var token = await GetGraphAccessTokenAsync();
        using var request = new HttpRequestMessage(method, $"https://graph.microsoft.com/v1.0/{path}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = new StringContent(
                JsonSerializer.Serialize(body),
                Encoding.UTF8,
                "application/json");
        }

        using var client = new HttpClient();
        using var response = await client.SendAsync(request);
        var content = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Microsoft Graph {method} '{path}' failed with HTTP {(int)response.StatusCode}: {content}");
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            return default;
        }

        using var document = JsonDocument.Parse(content);
        return document.RootElement.Clone();
    }

    private async Task<string> GetGraphAccessTokenAsync()
    {
        if (!string.IsNullOrWhiteSpace(_graphAccessToken))
        {
            return _graphAccessToken;
        }

        var token = await _credential.GetTokenAsync(
            new TokenRequestContext(MicrosoftGraphScope),
            CancellationToken.None);
        _graphAccessToken = token.Token;
        return token.Token;
    }

    private static GraphApplication ToGraphApplication(JsonElement document) => new(
        GetRequiredString(document, "id"),
        GetRequiredString(document, "appId"),
        GetRequiredString(document, "displayName"),
        document.Clone());

    private static string GetRequiredString(JsonElement value, string propertyName) =>
        GetOptionalString(value, propertyName)
            ?? throw new InvalidOperationException($"Microsoft Graph response did not contain '{propertyName}'.");

    private static string? GetOptionalString(JsonElement value, string propertyName) =>
        value.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

    private static List<string> GetStringArray(JsonElement value, params string[] path) =>
        GetArray(value, path)
            .Select(item => item.ValueKind == JsonValueKind.String ? item.GetString() : null)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Select(item => item!)
            .ToList();

    private static IReadOnlyList<JsonElement> GetArray(JsonElement value, params string[] path)
    {
        foreach (var segment in path)
        {
            if (!value.TryGetProperty(segment, out value) || value.ValueKind == JsonValueKind.Null)
            {
                return [];
            }
        }

        return value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().ToArray() : [];
    }

    private sealed record GraphApplication(
        string ObjectId,
        string ClientId,
        string DisplayName,
        JsonElement Document);

    private sealed record GraphDirectoryUser(string ObjectId, string UserPrincipalName);

    private sealed record FrontendClientSecret(string Value, string KeyId);
}

internal sealed record EntraApplicationValues(
    string TenantId,
    string Prefix,
    string FrontendObjectId,
    string FrontendClientId,
    string CatalogObjectId,
    string CatalogClientId,
    string? FrontendClientSecret,
    string? FrontendClientSecretKeyId,
    bool WasInitialized)
{
    public string FrontendDisplayName => $"{Prefix}-ORAKLLEARN-FRONTEND";

    public string CatalogDisplayName => $"{Prefix}-ORAKLLEARN-CATALOG";

    public string FrontendAudience => FrontendClientId;

    public string FrontendScope => $"api://{FrontendClientId}/{EntraApplicationProvisionerScope.UserAccess}";

    public string CatalogAudience => $"api://{CatalogClientId}";

    public string CatalogScope => $"api://{CatalogClientId}/{EntraApplicationProvisionerScope.UserAccess}";
}

internal static class EntraApplicationProvisionerScope
{
    public const string UserAccess = "user_access";
}
