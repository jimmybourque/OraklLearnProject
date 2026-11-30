using System.Text.Json;

namespace OraklLearnCli.Azure;

/// <summary>
/// Persists interactive values locally so a later run can offer them as prompt
/// defaults. This includes the secrets explicitly requested by the operator.
/// </summary>
internal static class UserInputStore
{
    private const string FileName = ".artifacts-inputs.json";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string? FindSingleOutputSubdirectory(string workingDirectory)
    {
        var outputSubdirectories = FindOutputSubdirectories(workingDirectory);
        return outputSubdirectories.Count == 1 ? outputSubdirectories[0] : null;
    }

    public static IReadOnlyList<string> FindOutputSubdirectories(string workingDirectory)
    {
        var artifactsRoot = Path.Combine(workingDirectory, ArtifactDirectory.RootDirectoryName);
        if (!Directory.Exists(artifactsRoot))
        {
            return [];
        }

        return Directory.EnumerateDirectories(artifactsRoot)
            .Where(directory => File.Exists(GetPath(directory)))
            .Select(Path.GetFileName)
            .Where(directory => !string.IsNullOrWhiteSpace(directory))
            .Select(directory => directory!)
            .OrderBy(directory => directory, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static void SanitizeLegacyCache(string workingDirectory, ProvisioningConsole console)
    {
        // Kept for compatibility with the existing startup flow. Secrets are
        // now valid persisted fields and must not be removed from the cache.
    }

    public static SavedUserInputs Load(string outputDirectory, ProvisioningConsole console)
    {
        var path = GetPath(outputDirectory);
        if (!File.Exists(path))
        {
            return new SavedUserInputs();
        }

        try
        {
            var serialized = File.ReadAllText(path);
            var inputs = JsonSerializer.Deserialize<SavedUserInputs>(serialized);
            if (inputs is null)
            {
                throw new InvalidOperationException("The saved input file is empty.");
            }

            console.WriteProgress($"Loaded saved defaults from '{path}'.");
            return inputs;
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"Unable to read saved inputs from '{path}'.", exception);
        }
    }

    public static SavedUserInputs LoadDockerImageDefaults(string workingDirectory, string? outputSubdirectory = null)
    {
        var selectedSubdirectory = outputSubdirectory ?? FindSingleOutputSubdirectory(workingDirectory);
        if (selectedSubdirectory is null)
        {
            return new SavedUserInputs();
        }

        var path = GetPath(ArtifactDirectory.GetPath(workingDirectory, selectedSubdirectory));
        if (!File.Exists(path))
        {
            return new SavedUserInputs();
        }

        try
        {
            return JsonSerializer.Deserialize<SavedUserInputs>(File.ReadAllText(path)) ?? new SavedUserInputs();
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException($"Unable to read saved inputs from '{path}'.", exception);
        }
    }

    public static void Save(
        AzureSubscription subscription,
        ProvisioningRequest request,
        ManualConfigurationValues manual,
        SavedUserInputs savedInputs,
        InitialAdminAccountProvisioningResult initialAdminAccount,
        string administratorUserPrincipalName,
        EntraApplicationRegistrationOptions entraRegistrationOptions,
        EntraApplicationValues entraApplications,
        AzureProvisionedValues azure,
        ProvisioningConsole console)
    {
        var outputDirectory = ArtifactDirectory.GetPath(Directory.GetCurrentDirectory(), request.OutputSubdirectory);
        Directory.CreateDirectory(outputDirectory);
        var path = GetPath(outputDirectory);
        var existingInputs = File.Exists(path)
            ? JsonSerializer.Deserialize<SavedUserInputs>(File.ReadAllText(path)) ?? new SavedUserInputs()
            : new SavedUserInputs();
        var inputs = new SavedUserInputs(
            subscription.Id,
            request.ResourceGroupName,
            request.Region,
            request.ServiceBusNamespaceName,
            request.StorageAccountName,
            request.OutputSubdirectory,
            manual.PublicDomain,
            manual.PublicUrlUser,
            manual.PublicUrlAdmin,
            manual.AzureAdTenantId,
            manual.AzureAdClientIdUserAdmin,
            manual.AzureAdAudienceUserAdmin,
            manual.AzureAdScopeUserAdmin,
            manual.AzureAdClientSecretUserAdmin,
            manual.AzureAdClientIdCatalog,
            manual.AzureAdAudienceCatalog,
            manual.AzureAdScopeCatalog,
            manual.AzureAdUserIdentityClaimCatalog,
            manual.AzureUserDisplayNameClaimCatalog,
            manual.OpenAiApiKey)
        {
            CorsAllowedOriginUser = manual.CorsAllowedOriginUser,
            CorsAllowedOriginAdmin = manual.CorsAllowedOriginAdmin,
            AdminFirstName = initialAdminAccount.Account?.FirstName ?? savedInputs.AdminFirstName,
            AdminLastName = initialAdminAccount.Account?.LastName ?? savedInputs.AdminLastName,
            AdminUserId = administratorUserPrincipalName,
            AdminCredits = initialAdminAccount.Account?.Credits ?? savedInputs.AdminCredits,
            EntraApplicationRegistrationPrefix = entraRegistrationOptions.Prefix,
            AzureAdClientSecretUserAdminKeyId = entraApplications.FrontendClientSecretKeyId,
            StorageAccountKey = azure.StorageAccountKey,
            ServiceBusQueueConnectionStrings = azure.ServiceBusConnectionStrings,
            DockerImagePrefix = savedInputs.DockerImagePrefix,
            DockerImageTag = savedInputs.DockerImageTag,
            DockerHubOrganizationAccessToken = existingInputs.DockerHubOrganizationAccessToken
                ?? savedInputs.DockerHubOrganizationAccessToken,
        };

        WriteCacheFile(path, inputs);
        console.WriteProgress($"Saved input defaults to '{path}'.");
    }

    public static void SaveSubscriptionSelection(
        string outputDirectory,
        AzureSubscription subscription,
        string outputSubdirectory,
        ProvisioningConsole console)
    {
        Directory.CreateDirectory(outputDirectory);
        var path = GetPath(outputDirectory);
        SavedUserInputs inputs;

        if (File.Exists(path))
        {
            var serialized = File.ReadAllText(path);
            inputs = JsonSerializer.Deserialize<SavedUserInputs>(serialized)
                ?? new SavedUserInputs();
        }
        else
        {
            inputs = new SavedUserInputs();
        }

        inputs = inputs with
        {
            SubscriptionId = subscription.Id,
            OutputSubdirectory = outputSubdirectory,
        };
        WriteCacheFile(path, inputs);
        console.WriteProgress($"Saved the selected subscription to '{path}'.");
    }

    public static void SaveDockerImagePublicationSettings(
        string outputDirectory,
        DockerImagePublicationSettings settings,
        ProvisioningConsole console)
    {
        Directory.CreateDirectory(outputDirectory);
        var path = GetPath(outputDirectory);
        var inputs = File.Exists(path)
            ? JsonSerializer.Deserialize<SavedUserInputs>(File.ReadAllText(path)) ?? new SavedUserInputs()
            : new SavedUserInputs();

        inputs = inputs with
        {
            DockerImagePrefix = settings.ImagePrefix,
            DockerImageTag = DockerImageTag.GetBaseVersion(settings.ImageTag) ?? inputs.DockerImageTag,
            DockerHubOrganizationAccessToken = settings.DockerHubOrganizationAccessToken ?? inputs.DockerHubOrganizationAccessToken,
        };
        WriteCacheFile(path, inputs);
        console.WriteProgress($"Saved Docker image publication settings to '{path}'.");
    }

    public static void SaveDockerHubOrganizationAccessToken(
        string outputDirectory,
        string accessToken,
        ProvisioningConsole console)
    {
        Directory.CreateDirectory(outputDirectory);
        var path = GetPath(outputDirectory);
        var inputs = File.Exists(path)
            ? JsonSerializer.Deserialize<SavedUserInputs>(File.ReadAllText(path)) ?? new SavedUserInputs()
            : new SavedUserInputs();

        inputs = inputs with { DockerHubOrganizationAccessToken = accessToken };
        WriteCacheFile(path, inputs);
        console.WriteProgress($"Saved Docker Hub organization access token to '{path}'.");
    }

    private static string GetPath(string outputDirectory) => Path.Combine(outputDirectory, FileName);

    private static void WriteCacheFile(string path, SavedUserInputs inputs)
    {
        var serialized = JsonSerializer.Serialize(inputs, JsonOptions) + Environment.NewLine;
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                WriteFile(path, serialized);
                return;
            }
            catch (UnauthorizedAccessException) when (attempt < 3)
            {
                Thread.Sleep(100);
            }
            catch (IOException) when (attempt < 3)
            {
                Thread.Sleep(100);
            }
            catch (UnauthorizedAccessException)
            {
                break;
            }
            catch (IOException)
            {
                break;
            }
        }

        var temporaryPath = Path.Combine(
            Path.GetDirectoryName(path) ?? throw new InvalidOperationException("The cache path has no parent directory."),
            $".{Guid.NewGuid():N}.artifacts-inputs.tmp");
        try
        {
            WriteFile(temporaryPath, serialized);
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static void WriteFile(string path, string serialized)
    {
        using var stream = new FileStream(
            path,
            FileMode.Create,
            FileAccess.Write,
            FileShare.ReadWrite,
            bufferSize: 4096,
            options: FileOptions.SequentialScan);
        using var writer = new StreamWriter(stream, new System.Text.UTF8Encoding(false));
        writer.Write(serialized);
    }

}

internal sealed record SavedUserInputs(
    string? SubscriptionId = null,
    string? ResourceGroupName = null,
    string? Region = null,
    string? ServiceBusNamespaceName = null,
    string? StorageAccountName = null,
    string? OutputSubdirectory = null,
    string? PublicDomain = null,
    string? PublicUrlUser = null,
    string? PublicUrlAdmin = null,
    string? AzureAdTenantId = null,
    string? AzureAdClientIdUserAdmin = null,
    string? AzureAdAudienceUserAdmin = null,
    string? AzureAdScopeUserAdmin = null,
    string? AzureAdClientSecretUserAdmin = null,
    string? AzureAdClientIdCatalog = null,
    string? AzureAdAudienceCatalog = null,
    string? AzureAdScopeCatalog = null,
    string? AzureAdUserIdentityClaimCatalog = null,
    string? AzureUserDisplayNameClaimCatalog = null,
    string? OpenAiApiKey = null,
    string? AdminFirstName = null,
    string? AdminLastName = null,
    string? AdminUserId = null,
    int? AdminCredits = null,
    string? EntraApplicationRegistrationPrefix = null,
    string? CorsAllowedOriginUser = null,
    string? CorsAllowedOriginAdmin = null,
    string? AzureAdClientSecretUserAdminKeyId = null,
    string? StorageAccountKey = null,
    IReadOnlyDictionary<string, string>? ServiceBusQueueConnectionStrings = null,
    string? DockerImagePrefix = null,
    string? DockerImageTag = null,
    string? DockerHubOrganizationAccessToken = null);
