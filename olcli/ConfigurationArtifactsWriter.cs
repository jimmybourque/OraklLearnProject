using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace OraklLearnCli.Azure;

/// <summary>
/// Produces the secret environment and JSON configuration files required by
/// each runtime module. The source files in the olcli template folders define
/// the required key set and output order.
/// </summary>
internal sealed class ConfigurationArtifactsWriter
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(false);
    private static readonly IReadOnlyDictionary<string, string> GeneratedComposeEnvironmentPaths =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [".containers-envs/user.env"] = "./user/user.env",
            [".containers-envs-secrets/user_secrets.env"] = "./user/user_secrets.env",
            [".containers-envs/admin.env"] = "./admin/admin.env",
            [".containers-envs-secrets/admin_secrets.env"] = "./admin/admin_secrets.env",
            [".containers-envs/generator.env"] = "./generator/generator.env",
            [".containers-envs-secrets/generator_secrets.env"] = "./generator/generator_secrets.env",
            [".containers-envs/indexer.env"] = "./indexer/indexer.env",
            [".containers-envs-secrets/indexer_secrets.env"] = "./indexer/indexer_secrets.env",
            [".containers-envs/catalog.env"] = "./catalog/catalog.env",
            [".containers-envs-secrets/catalog_secrets.env"] = "./catalog/catalog_secrets.env",
        };

    private readonly string _repositoryRoot;
    private readonly ProvisioningConsole _console;
    private readonly LocalJsonConfigurationDefaults _localJsonDefaults;

    public ConfigurationArtifactsWriter(
        string repositoryRoot,
        ProvisioningConsole console,
        OraklLearnCliSettings settings)
    {
        _repositoryRoot = repositoryRoot;
        _console = console;
        _localJsonDefaults = settings.LocalJsonConfiguration;
    }

    public string Write(
        ProvisioningRequest request,
        AzureProvisionedValues azure,
        ManualConfigurationValues manual)
    {
        var outputRoot = GetOutputDirectory(request.OutputSubdirectory);
        if (Directory.Exists(outputRoot))
        {
            _console.WriteProgress($"Updating generated configuration in '{outputRoot}'.");
        }

        Directory.CreateDirectory(outputRoot);

        var modules = BuildModules(request, azure, manual, _localJsonDefaults);
        foreach (var module in modules)
        {
            var outputDirectory = Path.Combine(outputRoot, module.Id);
            Directory.CreateDirectory(outputDirectory);

            CopyEnvironmentConfiguration(module, outputDirectory);
            WriteEnvironmentSecrets(module, outputDirectory);
            WriteApplicationSettingsSecrets(module, outputDirectory);
            _console.WriteProgress($"Generated '{module.Id}.env', '{module.Id}_secrets.env', and 'appsettings.secrets.json'.");
        }

        var dockerComposePath = WriteDockerCompose(outputRoot, modules);
        _console.WriteProgress($"Generated Docker Compose deployment file '{dockerComposePath}'.");

        return outputRoot;
    }

    private static string GetOutputDirectory(string outputSubdirectory) =>
        Path.GetFullPath(ArtifactDirectory.GetPath(Directory.GetCurrentDirectory(), outputSubdirectory));

    private static string ReplaceEnvironmentValue(string line, IReadOnlyDictionary<string, string> values)
    {
        var separator = line.IndexOf('=');
        if (separator <= 0)
        {
            return line;
        }

        var key = line[..separator];
        return values.TryGetValue(key, out var value) ? $"{key}={value}" : line;
    }

    private static void ValidateTemplateBindings(
        IEnumerable<string> templateLines,
        IReadOnlyDictionary<string, string> values,
        string templatePath)
    {
        var missingKeys = templateLines
            .Select(line => (Line: line, Separator: line.IndexOf('=')))
            .Where(item => item.Separator > 0)
            .Select(item => item.Line[..item.Separator])
            .Where(key => !values.ContainsKey(key))
            .ToArray();

        if (missingKeys.Length > 0)
        {
            throw new InvalidOperationException(
                $"The generated configuration is missing required settings from '{templatePath}': {string.Join(", ", missingKeys)}.");
        }
    }

    private void WriteEnvironmentSecrets(ModuleConfiguration module, string outputDirectory)
    {
        var templatePath = GetEnvironmentTemplatePath(module);
        var templateLines = File.ReadAllLines(templatePath);
        var values = module.Bindings
            .ToDictionary(binding => binding.EnvironmentKey, binding => binding.Value, StringComparer.Ordinal);
        ValidateTemplateBindings(templateLines, values, templatePath);
        var lines = templateLines.Select(line => ReplaceEnvironmentValue(line, values));
        File.WriteAllLines(Path.Combine(outputDirectory, $"{module.Id}_secrets.env"), lines, Utf8WithoutBom);
    }

    private void CopyEnvironmentConfiguration(ModuleConfiguration module, string outputDirectory)
    {
        var sourcePath = Path.Combine(
            TemplateDirectoryLocator.Get(_repositoryRoot, "templates-containers-envs"),
            $"{module.Id}.env");
        if (!File.Exists(sourcePath))
        {
            throw new InvalidOperationException($"Required environment configuration file '{sourcePath}' was not found.");
        }

        File.Copy(sourcePath, Path.Combine(outputDirectory, $"{module.Id}.env"), overwrite: true);
    }

    private string WriteDockerCompose(string outputRoot, IReadOnlyList<ModuleConfiguration> modules)
    {
        var sourcePath = Path.Combine(
            TemplateDirectoryLocator.Get(_repositoryRoot, "templates-docker-compose"),
            "docker-compose.yml");
        if (!File.Exists(sourcePath))
        {
            throw new InvalidOperationException($"Required Docker Compose file '{sourcePath}' was not found.");
        }

        var compose = File.ReadAllText(sourcePath);
        foreach (var mapping in GeneratedComposeEnvironmentPaths)
        {
            compose = compose.Replace(mapping.Key, mapping.Value, StringComparison.Ordinal);
        }

        var repositoryRelativePath = ToComposePath(Path.GetRelativePath(outputRoot, _repositoryRoot));
        compose = Regex.Replace(
            compose,
            @"(?m)^(\s*context:\s*)\.\s*$",
            match => $"{match.Groups[1].Value}{repositoryRelativePath}");
        ValidateDockerCompose(compose, modules, repositoryRelativePath);
        compose = "# Generated by ol for Docker Compose. Run it from this artifacts directory.\n" + compose;

        var outputPath = Path.Combine(outputRoot, "docker-compose.yml");
        File.WriteAllText(outputPath, compose, Utf8WithoutBom);
        return outputPath;
    }

    private static void ValidateDockerCompose(
        string compose,
        IReadOnlyList<ModuleConfiguration> modules,
        string repositoryRelativePath)
    {
        if (!Regex.IsMatch(compose, @"(?m)^services:\s*$"))
        {
            throw new InvalidOperationException("The generated Docker Compose file does not declare services.");
        }

        if (compose.Contains(".containers-envs", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The generated Docker Compose file still contains repository environment-file paths.");
        }

        if (Regex.IsMatch(compose, @"(?m)^\s*context:\s*\.\s*$"))
        {
            throw new InvalidOperationException("The generated Docker Compose file still uses the artifacts directory as its build context.");
        }

        if (!compose.Contains($"context: {repositoryRelativePath}", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("The generated Docker Compose file does not contain a repository-relative build context.");
        }

        foreach (var module in modules)
        {
            var environmentPath = $"./{module.Id}/{module.Id}.env";
            var secretsPath = $"./{module.Id}/{module.Id}_secrets.env";
            if (!compose.Contains(environmentPath, StringComparison.Ordinal) ||
                !compose.Contains(secretsPath, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"The generated Docker Compose file does not reference both environment files for '{module.Id}'.");
            }
        }
    }

    private void WriteApplicationSettingsSecrets(ModuleConfiguration module, string outputDirectory)
    {
        var templateLines = File.ReadAllLines(GetEnvironmentTemplatePath(module));
        var templateKeys = templateLines
            .Select(line => (Line: line, Separator: line.IndexOf('=')))
            .Where(item => item.Separator > 0)
            .Select(item => item.Line[..item.Separator])
            .ToHashSet(StringComparer.Ordinal);
        var root = new JsonObject();

        foreach (var binding in module.Bindings.Where(binding =>
                     binding.IncludeInJson && templateKeys.Contains(binding.EnvironmentKey)))
        {
            AddJsonValue(root, binding.JsonPath, binding.JsonValue);
        }

        var json = root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(outputDirectory, "appsettings.secrets.json"), json + Environment.NewLine, Utf8WithoutBom);
    }

    private string GetEnvironmentTemplatePath(ModuleConfiguration module) =>
        Path.Combine(
            TemplateDirectoryLocator.Get(_repositoryRoot, "templates-containers-envs-secrets"),
            $"{module.Id}_secrets.env");

    private static string ToComposePath(string path) =>
        path.Replace(Path.DirectorySeparatorChar, '/').Replace(Path.AltDirectorySeparatorChar, '/');

    private static void AddJsonValue(JsonObject root, IReadOnlyList<string> path, string value)
    {
        JsonNode current = root;
        for (var index = 0; index < path.Count; index++)
        {
            var isLast = index == path.Count - 1;
            var nextIsArray = !isLast && int.TryParse(path[index + 1], out _);

            if (current is JsonObject objectNode)
            {
                if (isLast)
                {
                    objectNode[path[index]] = value;
                    continue;
                }

                current = objectNode[path[index]] ??= nextIsArray ? new JsonArray() : new JsonObject();
                continue;
            }

            if (current is not JsonArray arrayNode || !int.TryParse(path[index], out var arrayIndex))
            {
                throw new InvalidOperationException($"Invalid JSON configuration path: {string.Join(':', path)}.");
            }

            while (arrayNode.Count <= arrayIndex)
            {
                arrayNode.Add(null);
            }

            if (isLast)
            {
                arrayNode[arrayIndex] = value;
                continue;
            }

            current = arrayNode[arrayIndex] ??= nextIsArray ? new JsonArray() : new JsonObject();
        }
    }

    private static IReadOnlyList<ModuleConfiguration> BuildModules(
        ProvisioningRequest request,
        AzureProvisionedValues azure,
        ManualConfigurationValues manual,
        LocalJsonConfigurationDefaults localJsonDefaults)
    {
        var admin = new ModuleConfiguration("admin");
        admin.Add("ApplicationInsights__ConnectionString", ["ApplicationInsights", "ConnectionString"], azure.ApplicationInsightsConnectionString, secret: true);
        admin.Add("ApplicationInsights__WorkspaceId", ["ApplicationInsights", "WorkspaceId"], azure.ApplicationInsightsWorkspaceId, secret: true);
        AddUserAdminAzureAd(admin, manual, localJsonDefaults, isAdmin: true);
        admin.Add("AppSettings__LogoutRedirectUrl", ["AppSettings", "LogoutRedirectUrl"], manual.AdminLogoutRedirectUrl, jsonValue: localJsonDefaults.AdminLogoutRedirectUrl);
        admin.Add("Catalog__BaseUrl", ["Catalog", "BaseUrl"], manual.CatalogBaseUrl, jsonValue: localJsonDefaults.CatalogBaseUrl);
        admin.Add("Catalog__Scopes__0", ["Catalog", "Scopes", "0"], manual.AzureAdScopeCatalog);
        admin.Add("Indexer__ConnectionString", ["Indexer", "ConnectionString"], azure.ServiceBusConnectionStrings["admin-indexing-send"], secret: true);
        AddStorage(admin, "Storage", request.StorageAccountName, azure.StorageAccountKey);
        AddOrigins(admin, manual.PublicUrlAdmin, azure.StorageBlobOrigin, manual.CorsAllowedOriginAdmin);

        var user = new ModuleConfiguration("user");
        AddUserAdminAzureAd(user, manual, localJsonDefaults, isAdmin: false);
        user.Add("ApiSettings__AdminPortalUrl", ["ApiSettings", "AdminPortalUrl"], manual.UserAdminPortalUrl, jsonValue: localJsonDefaults.UserAdminPortalUrl);
        user.Add("ApiSettings__LogoutRedirectUrl", ["ApiSettings", "LogoutRedirectUrl"], manual.UserLogoutRedirectUrl, jsonValue: localJsonDefaults.UserLogoutRedirectUrl);
        user.Add("ApplicationInsights__ConnectionString", ["ApplicationInsights", "ConnectionString"], azure.ApplicationInsightsConnectionString, secret: true);
        user.Add("Catalog__BaseUrl", ["Catalog", "BaseUrl"], manual.CatalogBaseUrl, jsonValue: localJsonDefaults.CatalogBaseUrl);
        user.Add("Catalog__Scopes__0", ["Catalog", "Scopes", "0"], manual.AzureAdScopeCatalog);
        AddOrigins(user, manual.PublicUrlUser, azure.StorageBlobOrigin, manual.CorsAllowedOriginUser);
        AddUserServiceBusTopology(user);
        user.Add("ServiceBus__Queues__0__ConnectionString", ["ServiceBus", "Queues", "0", "ConnectionString"], azure.ServiceBusConnectionStrings["user-slow-send"], secret: true);
        user.Add("ServiceBus__Queues__1__ConnectionString", ["ServiceBus", "Queues", "1", "ConnectionString"], azure.ServiceBusConnectionStrings["user-moderated-send"], secret: true);
        user.Add("ServiceBus__Queues__2__ConnectionString", ["ServiceBus", "Queues", "2", "ConnectionString"], azure.ServiceBusConnectionStrings["user-fast-send"], secret: true);
        user.Add("ServiceBus__Queues__3__ConnectionString", ["ServiceBus", "Queues", "3", "ConnectionString"], azure.ServiceBusConnectionStrings["user-indexing-send"], secret: true);
        AddStorage(user, "Storage", request.StorageAccountName, azure.StorageAccountKey);

        var generator = new ModuleConfiguration("generator");
        generator.Add("ApplicationInsights__ConnectionString", ["ApplicationInsights", "ConnectionString"], azure.ApplicationInsightsConnectionString, secret: true);
        AddStorage(generator, "Storage", request.StorageAccountName, azure.StorageAccountKey);
        AddGeneratorServiceBusTopology(generator);
        generator.Add("ServiceBus__Queues__0__ConnectionString", ["ServiceBus", "Queues", "0", "ConnectionString"], azure.ServiceBusConnectionStrings["generator-slow-listen"], secret: true);
        generator.Add("ServiceBus__Queues__1__ConnectionString", ["ServiceBus", "Queues", "1", "ConnectionString"], azure.ServiceBusConnectionStrings["generator-moderated-listen"], secret: true);
        generator.Add("ServiceBus__Queues__2__ConnectionString", ["ServiceBus", "Queues", "2", "ConnectionString"], azure.ServiceBusConnectionStrings["generator-fast-listen"], secret: true);
        for (var apiIndex = 0; apiIndex <= 3; apiIndex++)
        {
            generator.Add($"Inference__Apis__{apiIndex}__Secret", ["Inference", "Apis", apiIndex.ToString(), "Secret"], manual.OpenAiApiKey, secret: true);
        }

        var indexer = new ModuleConfiguration("indexer");
        indexer.Add("ApplicationInsights__ConnectionString", ["ApplicationInsights", "ConnectionString"], azure.ApplicationInsightsConnectionString, secret: true);
        indexer.Add("ServiceBus__QueueName", ["ServiceBus", "QueueName"], "indexing");
        indexer.Add("ServiceBus__ConnectionString", ["ServiceBus", "ConnectionString"], azure.ServiceBusConnectionStrings["indexer-indexing-listen"], secret: true);
        AddStorage(indexer, "Storage", request.StorageAccountName, azure.StorageAccountKey);

        var catalog = new ModuleConfiguration("catalog");
        catalog.Add("ApplicationInsights__ConnectionString", ["ApplicationInsights", "ConnectionString"], azure.ApplicationInsightsConnectionString, secret: true);
        AddCatalogAzureAd(catalog, manual);
        AddStorage(catalog, "CatalogStorage", request.StorageAccountName, azure.StorageAccountKey);

        return [admin, user, generator, indexer, catalog];
    }

    private static void AddUserAdminAzureAd(
        ModuleConfiguration module,
        ManualConfigurationValues manual,
        LocalJsonConfigurationDefaults localJsonDefaults,
        bool isAdmin)
    {
        module.Add("AzureAd__Instance", ["AzureAd", "Instance"], manual.AzureAdInstance);
        module.Add("AzureAd__Domain", ["AzureAd", "Domain"], manual.PublicDomain);
        module.Add("AzureAd__TenantId", ["AzureAd", "TenantId"], manual.AzureAdTenantId);
        module.Add("AzureAd__ClientId", ["AzureAd", "ClientId"], manual.AzureAdClientIdUserAdmin);
        module.Add("AzureAd__Audience", ["AzureAd", "Audience"], manual.AzureAdAudienceUserAdmin);
        module.Add("AzureAd__Scope", ["AzureAd", "Scope"], manual.AzureAdScopeUserAdmin);
        module.Add("AzureAd__ClientSecret", ["AzureAd", "ClientSecret"], manual.AzureAdClientSecretUserAdmin, secret: true);
        module.Add(
            "AzureAd__CallbackPath",
            ["AzureAd", "CallbackPath"],
            isAdmin ? manual.AdminCallbackPath : manual.UserCallbackPath,
            jsonValue: isAdmin ? localJsonDefaults.AdminCallbackPath : localJsonDefaults.UserCallbackPath);
    }

    private static void AddCatalogAzureAd(ModuleConfiguration module, ManualConfigurationValues manual)
    {
        module.Add("AzureAd__Instance", ["AzureAd", "Instance"], manual.AzureAdInstance);
        module.Add("AzureAd__Domain", ["AzureAd", "Domain"], manual.PublicDomain);
        module.Add("AzureAd__TenantId", ["AzureAd", "TenantId"], manual.AzureAdTenantId);
        module.Add("AzureAd__ClientId", ["AzureAd", "ClientId"], manual.AzureAdClientIdCatalog);
        module.Add(
            "AzureAd__Audience",
            ["AzureAd", "Audience"],
            NormalizeCatalogAudience(manual.AzureAdClientIdCatalog, manual.AzureAdAudienceCatalog));
        module.Add("AzureAd__Scope", ["AzureAd", "Scope"], manual.AzureAdScopeCatalog);
        module.Add("OpenId__UserIdentityIdClaim", ["OpenId", "UserIdentityIdClaim"], manual.AzureAdUserIdentityClaimCatalog);
        module.Add("OpenId__UserDisplayNameClaim", ["OpenId", "UserDisplayNameClaim"], manual.AzureUserDisplayNameClaimCatalog);
    }

    /// <summary>
    /// Catalog access tokens use the application's identifier URI as their <c>aud</c>
    /// claim. Older saved configuration used the bare client ID, which makes the
    /// Catalog reject otherwise valid on-behalf-of tokens.
    /// </summary>
    internal static string NormalizeCatalogAudience(string catalogClientId, string configuredAudience)
    {
        var clientId = catalogClientId.Trim();
        return string.Equals(configuredAudience.Trim(), clientId, StringComparison.OrdinalIgnoreCase)
            ? $"api://{clientId}"
            : configuredAudience;
    }

    private static void AddStorage(ModuleConfiguration module, string section, string accountName, string accountKey)
    {
        module.Add($"{section}__AccountName", [section, "AccountName"], accountName);
        module.Add($"{section}__AccountKey", [section, "AccountKey"], accountKey, secret: true);
    }

    private static void AddOrigins(ModuleConfiguration module, string serverOrigin, string blobOrigin, string corsOrigin)
    {
        module.Add("Security__Headers__AllowedServerOrigins__0", ["Security", "Headers", "AllowedServerOrigins", "0"], serverOrigin, includeInJson: false);
        module.Add("Security__Headers__AllowedBlobOrigins__0", ["Security", "Headers", "AllowedBlobOrigins", "0"], blobOrigin, includeInJson: false);
        module.Add("Security__Cors__AllowedOrigins__0", ["Security", "Cors", "AllowedOrigins", "0"], corsOrigin, includeInJson: false);
    }

    private static void AddUserServiceBusTopology(ModuleConfiguration module)
    {
        var queues = new[]
        {
            (Name: "slow", IsDefault: false),
            (Name: "moderated", IsDefault: true),
            (Name: "fast", IsDefault: false),
            (Name: "indexing", IsDefault: false),
        };

        for (var index = 0; index < queues.Length; index++)
        {
            module.Add($"ServiceBus__Queues__{index}__QueueName", ["ServiceBus", "Queues", index.ToString(), "QueueName"], queues[index].Name);
            module.Add($"ServiceBus__Queues__{index}__IsDefault", ["ServiceBus", "Queues", index.ToString(), "IsDefault"], queues[index].IsDefault);
        }

        var classMap = new[]
        {
            (ClassType: "JbtiEvolution.OraklLearn.Types.Messaging.BookGeneratorMessageV1", QueueName: "slow"),
            (ClassType: "JbtiEvolution.OraklLearn.Types.Messaging.FinetunePromptMessageV1", QueueName: "fast"),
            (ClassType: "JbtiEvolution.OraklLearn.Types.Messaging.ExamReviewMessageV1", QueueName: "fast"),
            (ClassType: "JbtiEvolution.OraklLearn.Types.Messaging.SpellingCheckMDMessageV1", QueueName: "fast"),
            (ClassType: "JbtiEvolution.OraklLearn.Types.Messaging.BookRegeneratorMessageV1", QueueName: "slow"),
        };

        for (var index = 0; index < classMap.Length; index++)
        {
            module.Add($"ServiceBus__ClassMap__{index}__ClassType", ["ServiceBus", "ClassMap", index.ToString(), "ClassType"], classMap[index].ClassType);
            module.Add($"ServiceBus__ClassMap__{index}__QueueName", ["ServiceBus", "ClassMap", index.ToString(), "QueueName"], classMap[index].QueueName);
        }

        module.Add("Indexer__QueueName", ["Indexer", "QueueName"], "indexing");
    }

    private static void AddGeneratorServiceBusTopology(ModuleConfiguration module)
    {
        module.Add("ServiceBus__ActiveQueue", ["ServiceBus", "ActiveQueue"], "slow");
        var queueNames = new[] { "slow", "moderated", "fast" };
        for (var index = 0; index < queueNames.Length; index++)
        {
            module.Add($"ServiceBus__Queues__{index}__QueueName", ["ServiceBus", "Queues", index.ToString(), "QueueName"], queueNames[index]);
        }
    }

    private sealed class ModuleConfiguration
    {
        public ModuleConfiguration(string id)
        {
            Id = id;
        }

        public string Id { get; }

        public List<ConfigurationBinding> Bindings { get; } = [];

        public void Add(
            string environmentKey,
            string[] jsonPath,
            string environmentValue,
            bool secret = false,
            string? jsonValue = null,
            bool includeInJson = true) =>
            Bindings.Add(new ConfigurationBinding(
                environmentKey,
                jsonPath,
                environmentValue,
                jsonValue ?? environmentValue,
                includeInJson));

        public void Add(string environmentKey, string[] jsonPath, bool value, bool secret = false) =>
            Add(environmentKey, jsonPath, value ? "true" : "false", secret);
    }

    private sealed record ConfigurationBinding(
        string EnvironmentKey,
        IReadOnlyList<string> JsonPath,
        string EnvironmentValue,
        string JsonValue,
        bool IncludeInJson)
    {
        public string Value => EnvironmentValue;
    }
}
