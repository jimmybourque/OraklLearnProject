using Azure;
using Azure.Core;
using Azure.ResourceManager;
using Azure.ResourceManager.ApplicationInsights;
using Azure.ResourceManager.ApplicationInsights.Models;
using Azure.ResourceManager.OperationalInsights;
using Azure.ResourceManager.OperationalInsights.Models;
using Azure.ResourceManager.Resources;
using Azure.ResourceManager.Resources.Models;
using Azure.ResourceManager.ServiceBus;
using Azure.ResourceManager.ServiceBus.Models;
using Azure.ResourceManager.Storage;
using Azure.ResourceManager.Storage.Models;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace OraklLearnCli.Azure;

/// <summary>
/// Creates or reuses Azure resources and enforces the Application Insights
/// observability settings required by OraklLearn.
/// </summary>
internal sealed class AzureInfrastructureProvisioner
{
    private const string ProfileContainerName = "profile";
    private const string CatalogContainerName = "catalog";
    private const int ApplicationInsightsRetentionInDays = 30;
    private const double ApplicationInsightsSamplingPercentage = 100d;
    private const string DefaultCostProfileBlobName = "system/default-cost.json";
    private const string DefaultBookImageBlobName = "common/images/front-book-magicbox.png";
    private const string DefaultBookImageFileName = "front-book-magicbox.png";
    private const string GeneratorLogoJbtiBlobName = "Logo_JBTI-Cloud-gradient-2in.png";
    private const string GeneratorLogoJbtiFileName = "Logo_JBTI-Cloud-gradient-2in.png";
    private const string GeneratorLogoOraklLearnBlobName = "Logo_OraklLearn.png";
    private const string GeneratorLogoOraklLearnFileName = "Logo_OraklLearn.png";
    private const string CommonCatalogBlobPrefix = "common/";
    private const string LegalNoticeEnglishBlobName = "LegalNotice-en.mp3";
    private const string LegalNoticeFrenchBlobName = "LegalNotice-fr.mp3";

    private const string DefaultCostProfileJson = """
        {
          "minimum": 1,
          "imageBook": 0.1,
          "sectionText": 0.1,
          "sectionAudio": 0.2,
          "sectionQuiz": 0.05,
          "chapterImage": 0.1,
          "chapterTextBase": 0.1,
          "chapterTextLevel": 0.1,
          "chapterAudioBase": 0.1,
          "chapterAudioLevel": 0.05,
          "examChapter": 0.3,
          "exam25Questions": 1,
          "finetune": 0.1,
          "bookStructure": 2,
          "deepStructure": 4
        }
        """;

    private static readonly string[] BlobContainerNames =
    [
        ProfileContainerName,
        CatalogContainerName,
        "transaction-tracing",
        "exam-revision-project",
        "exam-editor-caching",
        "book-editor-caching",
        "transaction-working",
        "indexer",
        "mutex",
    ];

    private readonly ArmClient _client;
    private readonly ProvisioningConsole _console;

    public AzureInfrastructureProvisioner(TokenCredential credential, ProvisioningConsole console)
    {
        _client = new ArmClient(credential);
        _console = console;
    }

    public async Task<AzureProvisionedValues> ProvisionAsync(ProvisioningRequest request)
    {
        var subscription = _client.GetSubscriptionResource(
            new ResourceIdentifier($"/subscriptions/{request.SubscriptionId}"));
        var resourceGroup = await GetOrCreateResourceGroupAsync(subscription, request);
        var storage = await GetOrCreateStorageAccountAsync(resourceGroup, request);
        storage = await EnsurePublicBlobNetworkAccessAsync(storage);
        var storageKey = await GetStorageAccountKeyAsync(storage);
        await ValidateBlobEndpointAsync(request.StorageAccountName, storageKey);
        await GetOrCreateBlobContainersAsync(storage);
        await GetOrCreateDefaultCostProfileAsync(request.StorageAccountName, storageKey);
        await UploadDefaultBookImageAsync(request.StorageAccountName, storageKey);
        await UploadGeneratorLogoAsync(request.StorageAccountName, storageKey);
        await UploadOraklLearnLogoAsync(request.StorageAccountName, storageKey);
        await UploadLegalNoticeAudioAsync(request.StorageAccountName, storageKey, LegalNoticeEnglishBlobName);
        await UploadLegalNoticeAudioAsync(request.StorageAccountName, storageKey, LegalNoticeFrenchBlobName);

        var serviceBusNamespace = await GetOrCreateServiceBusNamespaceAsync(resourceGroup, request);
        var serviceBusConnectionStrings = await GetOrCreateServiceBusConnectionStringsAsync(serviceBusNamespace);
        var applicationInsights = await GetOrCreateApplicationInsightsAsync(resourceGroup, request);
        return new AzureProvisionedValues(
            storageKey,
            $"https://{request.StorageAccountName}.blob.core.windows.net",
            applicationInsights.ConnectionString,
            applicationInsights.WorkspaceId,
            applicationInsights.ResourceId,
            applicationInsights.WorkspaceResourceId,
            serviceBusConnectionStrings);
    }

    public async Task ProvisionOperationsWorkbookAsync(
        ProvisioningRequest request,
        AzureProvisionedValues azure,
        string environmentPrefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(environmentPrefix);

        var subscription = _client.GetSubscriptionResource(
            new ResourceIdentifier($"/subscriptions/{request.SubscriptionId}"));
        var resourceGroup = subscription.GetResourceGroups().Get(request.ResourceGroupName);
        await GetOrCreateOperationsWorkbookAsync(
            resourceGroup,
            request.Region,
            azure.ApplicationInsightsResourceId,
            azure.ApplicationInsightsWorkspaceResourceId,
            environmentPrefix);
    }

    private async Task<ResourceGroupResource> GetOrCreateResourceGroupAsync(
        SubscriptionResource subscription,
        ProvisioningRequest request)
    {
        var groups = subscription.GetResourceGroups();
        var existing = await groups.GetIfExistsAsync(request.ResourceGroupName);
        if (existing.HasValue)
        {
            _console.WriteProgress($"Reusing resource group '{request.ResourceGroupName}'.");
            return existing.Value;
        }

        _console.WriteProgress($"Creating resource group '{request.ResourceGroupName}'.");
        var operation = await groups.CreateOrUpdateAsync(
            WaitUntil.Completed,
            request.ResourceGroupName,
            new ResourceGroupData(request.Region));
        return operation.Value;
    }

    private async Task<StorageAccountResource> GetOrCreateStorageAccountAsync(
        ResourceGroupResource resourceGroup,
        ProvisioningRequest request)
    {
        var accounts = resourceGroup.GetStorageAccounts();
        var existing = await accounts.GetIfExistsAsync(request.StorageAccountName);
        if (existing.HasValue)
        {
            _console.WriteProgress($"Reusing Storage account '{request.StorageAccountName}'.");
            return existing.Value;
        }

        _console.WriteProgress($"Creating Storage account '{request.StorageAccountName}'.");
        var content = new StorageAccountCreateOrUpdateContent(
            new StorageSku(StorageSkuName.StandardLrs),
            StorageKind.StorageV2,
            request.Region)
        {
            EnableHttpsTrafficOnly = true,
            MinimumTlsVersion = StorageMinimumTlsVersion.Tls1_2,
            AllowBlobPublicAccess = false,
            PublicNetworkAccess = StoragePublicNetworkAccess.Enabled,
            NetworkRuleSet = new StorageAccountNetworkRuleSet(StorageNetworkDefaultAction.Allow),
        };
        var operation = await accounts.CreateOrUpdateAsync(
            WaitUntil.Completed,
            request.StorageAccountName,
            content);
        return operation.Value;
    }

    private async Task<StorageAccountResource> EnsurePublicBlobNetworkAccessAsync(StorageAccountResource storage)
    {
        var current = (await storage.GetAsync()).Value
            ?? throw new InvalidOperationException($"Storage account '{storage.Data.Name}' could not be read after provisioning.");
        var allowsPublicNetworkAccess = current.Data.PublicNetworkAccess == StoragePublicNetworkAccess.Enabled;
        var allowsUnmatchedNetworks = current.Data.NetworkRuleSet?.DefaultAction != StorageNetworkDefaultAction.Deny;
        if (allowsPublicNetworkAccess && allowsUnmatchedNetworks)
        {
            _console.WriteProgress($"Storage account '{current.Data.Name}' allows public Blob HTTPS access.");
            return current;
        }

        _console.WriteProgress($"Enabling public Blob HTTPS access for Storage account '{current.Data.Name}'.");
        var update = new StorageAccountPatch
        {
            PublicNetworkAccess = StoragePublicNetworkAccess.Enabled,
            NetworkRuleSet = new StorageAccountNetworkRuleSet(StorageNetworkDefaultAction.Allow),
        };
        return (await current.UpdateAsync(update)).Value;
    }

    private async Task<string> GetStorageAccountKeyAsync(StorageAccountResource storage)
    {
        const string keyName = "key1";
        _console.WriteProgress($"Reading the '{keyName}' access key for Storage account '{storage.Data.Name}'.");
        await foreach (var key in storage.GetKeysAsync())
        {
            if (string.Equals(key.KeyName, keyName, StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(key.Value))
            {
                return key.Value;
            }
        }

        throw new InvalidOperationException($"The Storage account did not return the '{keyName}' access key.");
    }

    private async Task ValidateBlobEndpointAsync(string storageAccountName, string storageKey)
    {
        _console.WriteProgress($"Validating Blob HTTPS access for Storage account '{storageAccountName}'.");
        try
        {
            var serviceClient = new BlobServiceClient(
                new Uri($"https://{storageAccountName}.blob.core.windows.net"),
                new StorageSharedKeyCredential(storageAccountName, storageKey));
            await serviceClient.GetPropertiesAsync();
            _console.WriteSuccess($"Blob HTTPS access is available for Storage account '{storageAccountName}'.");
        }
        catch (Exception exception) when (exception is RequestFailedException or HttpRequestException)
        {
            throw new InvalidOperationException(
                $"Cannot reach the Blob HTTPS endpoint for Storage account '{storageAccountName}'. " +
                "Verify outbound TCP port 443 access to '*.blob.core.windows.net' and the Storage account network settings.",
                exception);
        }
    }

    private async Task GetOrCreateBlobContainersAsync(StorageAccountResource storage)
    {
        var blobService = storage.GetBlobService();
        var containers = blobService.GetBlobContainers();

        foreach (var containerName in BlobContainerNames)
        {
            var existing = await containers.GetIfExistsAsync(containerName);
            if (existing.HasValue)
            {
                _console.WriteProgress($"Reusing Blob container '{containerName}'.");
                continue;
            }

            _console.WriteProgress($"Creating Blob container '{containerName}'.");
            await containers.CreateOrUpdateAsync(WaitUntil.Completed, containerName, new BlobContainerData());
        }
    }

    private async Task GetOrCreateDefaultCostProfileAsync(string storageAccountName, string storageKey)
    {
        var serviceClient = new BlobServiceClient(
            new Uri($"https://{storageAccountName}.blob.core.windows.net"),
            new StorageSharedKeyCredential(storageAccountName, storageKey));
        var blob = serviceClient
            .GetBlobContainerClient(ProfileContainerName)
            .GetBlobClient(DefaultCostProfileBlobName);

        if (await blob.ExistsAsync())
        {
            _console.WriteProgress($"Reusing Blob '{ProfileContainerName}/{DefaultCostProfileBlobName}'.");
            return;
        }

        _console.WriteProgress($"Creating Blob '{ProfileContainerName}/{DefaultCostProfileBlobName}'.");
        try
        {
            await blob.UploadAsync(
                BinaryData.FromString(DefaultCostProfileJson),
                new BlobUploadOptions
                {
                    Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All },
                    HttpHeaders = new BlobHttpHeaders { ContentType = "application/json" },
                });
        }
        catch (RequestFailedException exception) when (exception.Status == 412)
        {
            // A concurrent provisioner created the blob after the existence check.
            _console.WriteProgress($"Reusing Blob '{ProfileContainerName}/{DefaultCostProfileBlobName}'.");
        }
    }

    private async Task UploadDefaultBookImageAsync(string storageAccountName, string storageKey)
    {
        var imagePath = Path.Combine(AppContext.BaseDirectory, "assets", DefaultBookImageFileName);
        if (!File.Exists(imagePath))
        {
            throw new InvalidOperationException($"The default OraklLearn cover image '{imagePath}' was not found.");
        }

        var serviceClient = new BlobServiceClient(
            new Uri($"https://{storageAccountName}.blob.core.windows.net"),
            new StorageSharedKeyCredential(storageAccountName, storageKey));
        var blob = serviceClient
            .GetBlobContainerClient(CatalogContainerName)
            .GetBlobClient(DefaultBookImageBlobName);

        if (await blob.ExistsAsync())
        {
            _console.WriteProgress($"Reusing Blob '{CatalogContainerName}/{DefaultBookImageBlobName}'.");
            return;
        }

        _console.WriteProgress($"Uploading default OraklLearn cover image to '{CatalogContainerName}/{DefaultBookImageBlobName}'.");
        await using var imageStream = File.OpenRead(imagePath);
        try
        {
            await blob.UploadAsync(
                imageStream,
                new BlobUploadOptions
                {
                    Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All },
                    HttpHeaders = new BlobHttpHeaders { ContentType = "image/png" },
                });
        }
        catch (RequestFailedException exception) when (exception.Status == 412)
        {
            _console.WriteProgress($"Reusing Blob '{CatalogContainerName}/{DefaultBookImageBlobName}'.");
        }
    }

    private async Task UploadGeneratorLogoAsync(string storageAccountName, string storageKey)
    {
        var imagePath = Path.Combine(AppContext.BaseDirectory, "assets", GeneratorLogoJbtiFileName);
        if (!File.Exists(imagePath))
        {
            throw new InvalidOperationException($"The generator logo '{imagePath}' was not found.");
        }

        var serviceClient = new BlobServiceClient(
            new Uri($"https://{storageAccountName}.blob.core.windows.net"),
            new StorageSharedKeyCredential(storageAccountName, storageKey));
        var blob = serviceClient
            .GetBlobContainerClient(CatalogContainerName)
            .GetBlobClient(GeneratorLogoJbtiBlobName);

        if (await blob.ExistsAsync())
        {
            _console.WriteProgress($"Reusing Blob '{CatalogContainerName}/{GeneratorLogoJbtiBlobName}'.");
            return;
        }

        _console.WriteProgress($"Uploading generator logo to '{CatalogContainerName}/{GeneratorLogoJbtiBlobName}'.");
        await using var imageStream = File.OpenRead(imagePath);
        try
        {
            await blob.UploadAsync(
                imageStream,
                new BlobUploadOptions
                {
                    Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All },
                    HttpHeaders = new BlobHttpHeaders { ContentType = "image/png" },
                });
        }
        catch (RequestFailedException exception) when (exception.Status == 412)
        {
            _console.WriteProgress($"Reusing Blob '{CatalogContainerName}/{GeneratorLogoJbtiBlobName}'.");
        }
    }

    private async Task UploadOraklLearnLogoAsync(string storageAccountName, string storageKey)
    {
        var imagePath = Path.Combine(AppContext.BaseDirectory, "assets", GeneratorLogoOraklLearnFileName);
        if (!File.Exists(imagePath))
        {
            throw new InvalidOperationException($"The OraklLearn logo '{imagePath}' was not found.");
        }

        var serviceClient = new BlobServiceClient(
            new Uri($"https://{storageAccountName}.blob.core.windows.net"),
            new StorageSharedKeyCredential(storageAccountName, storageKey));
        var blob = serviceClient
            .GetBlobContainerClient(CatalogContainerName)
            .GetBlobClient(GeneratorLogoOraklLearnBlobName);

        if (await blob.ExistsAsync())
        {
            _console.WriteProgress($"Reusing Blob '{CatalogContainerName}/{GeneratorLogoOraklLearnBlobName}'.");
            return;
        }

        _console.WriteProgress($"Uploading OraklLearn logo to '{CatalogContainerName}/{GeneratorLogoOraklLearnBlobName}'.");
        await using var imageStream = File.OpenRead(imagePath);
        try
        {
            await blob.UploadAsync(
                imageStream,
                new BlobUploadOptions
                {
                    Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All },
                    HttpHeaders = new BlobHttpHeaders { ContentType = "image/png" },
                });
        }
        catch (RequestFailedException exception) when (exception.Status == 412)
        {
            _console.WriteProgress($"Reusing Blob '{CatalogContainerName}/{GeneratorLogoOraklLearnBlobName}'.");
        }
    }

    private async Task UploadLegalNoticeAudioAsync(string storageAccountName, string storageKey, string fileName)
    {
        var audioPath = Path.Combine(AppContext.BaseDirectory, "assets", fileName);
        if (!File.Exists(audioPath))
        {
            throw new InvalidOperationException($"The legal notice audio file '{audioPath}' was not found.");
        }

        var blobName = $"{CommonCatalogBlobPrefix}{fileName}";

        var serviceClient = new BlobServiceClient(
            new Uri($"https://{storageAccountName}.blob.core.windows.net"),
            new StorageSharedKeyCredential(storageAccountName, storageKey));
        var blob = serviceClient
            .GetBlobContainerClient(CatalogContainerName)
            .GetBlobClient(blobName);

        if (await blob.ExistsAsync())
        {
            _console.WriteProgress($"Reusing Blob '{CatalogContainerName}/{blobName}'.");
            return;
        }

        _console.WriteProgress($"Uploading legal notice audio to '{CatalogContainerName}/{blobName}'.");
        await using var audioStream = File.OpenRead(audioPath);
        try
        {
            await blob.UploadAsync(
                audioStream,
                new BlobUploadOptions
                {
                    Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All },
                    HttpHeaders = new BlobHttpHeaders { ContentType = "audio/mpeg" },
                });
        }
        catch (RequestFailedException exception) when (exception.Status == 412)
        {
            _console.WriteProgress($"Reusing Blob '{CatalogContainerName}/{blobName}'.");
        }
    }

    private async Task<ServiceBusNamespaceResource> GetOrCreateServiceBusNamespaceAsync(
        ResourceGroupResource resourceGroup,
        ProvisioningRequest request)
    {
        var namespaces = resourceGroup.GetServiceBusNamespaces();
        var existing = await namespaces.GetIfExistsAsync(request.ServiceBusNamespaceName);
        if (existing.HasValue)
        {
            _console.WriteProgress($"Reusing Service Bus namespace '{request.ServiceBusNamespaceName}'.");
            return existing.Value;
        }

        _console.WriteProgress($"Creating Service Bus namespace '{request.ServiceBusNamespaceName}' (Basic).");
        var content = new ServiceBusNamespaceData(request.Region)
        {
            Sku = new ServiceBusSku(ServiceBusSkuName.Basic),
            MinimumTlsVersion = ServiceBusMinimumTlsVersion.Tls1_2,
        };
        var operation = await namespaces.CreateOrUpdateAsync(
            WaitUntil.Completed,
            request.ServiceBusNamespaceName,
            content);
        return operation.Value;
    }

    private async Task<IReadOnlyDictionary<string, string>> GetOrCreateServiceBusConnectionStringsAsync(
        ServiceBusNamespaceResource serviceBusNamespace)
    {
        var queues = serviceBusNamespace.GetServiceBusQueues();
        var slow = await GetOrCreateQueueAsync(queues, "slow");
        var moderated = await GetOrCreateQueueAsync(queues, "moderated");
        var fast = await GetOrCreateQueueAsync(queues, "fast");
        var indexing = await GetOrCreateQueueAsync(queues, "indexing");

        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["admin-indexing-send"] = await GetConnectionStringAsync(indexing, "orakllearn-admin-send", ServiceBusAccessRight.Send),
            ["user-slow-send"] = await GetConnectionStringAsync(slow, "orakllearn-user-send", ServiceBusAccessRight.Send),
            ["user-moderated-send"] = await GetConnectionStringAsync(moderated, "orakllearn-user-send", ServiceBusAccessRight.Send),
            ["user-fast-send"] = await GetConnectionStringAsync(fast, "orakllearn-user-send", ServiceBusAccessRight.Send),
            ["user-indexing-send"] = await GetConnectionStringAsync(indexing, "orakllearn-user-send", ServiceBusAccessRight.Send),
            ["generator-slow-listen"] = await GetConnectionStringAsync(slow, "orakllearn-generator-listen", ServiceBusAccessRight.Listen),
            ["generator-moderated-listen"] = await GetConnectionStringAsync(moderated, "orakllearn-generator-listen", ServiceBusAccessRight.Listen),
            ["generator-fast-listen"] = await GetConnectionStringAsync(fast, "orakllearn-generator-listen", ServiceBusAccessRight.Listen),
            ["indexer-indexing-listen"] = await GetConnectionStringAsync(indexing, "orakllearn-indexer-listen", ServiceBusAccessRight.Listen),
        };

        return values;
    }

    private async Task<ServiceBusQueueResource> GetOrCreateQueueAsync(
        ServiceBusQueueCollection queues,
        string queueName)
    {
        var existing = await queues.GetIfExistsAsync(queueName);
        if (existing.HasValue)
        {
            _console.WriteProgress($"Reusing Service Bus queue '{queueName}'.");
            return existing.Value;
        }

        _console.WriteProgress($"Creating Service Bus queue '{queueName}'.");
        var operation = await queues.CreateOrUpdateAsync(WaitUntil.Completed, queueName, new ServiceBusQueueData());
        return operation.Value;
    }

    private async Task<string> GetConnectionStringAsync(
        ServiceBusQueueResource queue,
        string ruleName,
        ServiceBusAccessRight right)
    {
        var rules = queue.GetServiceBusQueueAuthorizationRules();
        var existing = await rules.GetIfExistsAsync(ruleName);
        ServiceBusQueueAuthorizationRuleResource rule;

        if (existing.HasValue)
        {
            _console.WriteProgress($"Reusing Service Bus policy '{ruleName}' for '{queue.Data.Name}'.");
            rule = existing.Value
                ?? throw new InvalidOperationException($"Service Bus policy '{ruleName}' could not be loaded.");

            if (rule.Data.Rights.Count != 1 || rule.Data.Rights[0] != right)
            {
                _console.WriteProgress($"Aligning Service Bus policy '{ruleName}' to {right} rights.");
                rule = await CreateOrUpdateRuleAsync(rules, ruleName, right);
            }
        }
        else
        {
            _console.WriteProgress($"Creating Service Bus policy '{ruleName}' with {right} rights.");
            rule = await CreateOrUpdateRuleAsync(rules, ruleName, right);
        }

        var keys = (await rule.GetKeysAsync()).Value
            ?? throw new InvalidOperationException($"Service Bus policy '{ruleName}' did not return access keys.");
        return keys.PrimaryConnectionString
            ?? throw new InvalidOperationException($"Service Bus policy '{ruleName}' did not return a primary connection string.");
    }

    private static async Task<ServiceBusQueueAuthorizationRuleResource> CreateOrUpdateRuleAsync(
        ServiceBusQueueAuthorizationRuleCollection rules,
        string ruleName,
        ServiceBusAccessRight right)
    {
        var data = new ServiceBusAuthorizationRuleData();
        data.Rights.Add(right);
        return (await rules.CreateOrUpdateAsync(WaitUntil.Completed, ruleName, data)).Value
            ?? throw new InvalidOperationException($"Service Bus policy '{ruleName}' could not be created or updated.");
    }

    private async Task<ApplicationInsightsProvisionedValues> GetOrCreateApplicationInsightsAsync(
        ResourceGroupResource resourceGroup,
        ProvisioningRequest request)
    {
        var workspaceName = $"{request.ServiceBusNamespaceName}-logs";
        var workspace = await GetOrCreateLogAnalyticsWorkspaceAsync(resourceGroup, workspaceName, request.Region);

        var applicationInsightsName = $"{request.ServiceBusNamespaceName}-insights";
        var components = resourceGroup.GetApplicationInsightsComponents();
        var existing = await components.GetIfExistsAsync(applicationInsightsName);
        ApplicationInsightsComponentResource component;

        if (existing.HasValue)
        {
            _console.WriteProgress($"Reusing Application Insights '{applicationInsightsName}'.");
            component = existing.Value
                ?? throw new InvalidOperationException($"Application Insights '{applicationInsightsName}' could not be loaded.");
        }
        else
        {
            _console.WriteProgress($"Creating Application Insights '{applicationInsightsName}'.");
            var data = new ApplicationInsightsComponentData(request.Region, "web")
            {
                ApplicationType = ApplicationInsightsApplicationType.Web,
                WorkspaceResourceId = workspace.Id,
                RetentionInDays = ApplicationInsightsRetentionInDays,
                SamplingPercentage = ApplicationInsightsSamplingPercentage,
            };
            component = (await components.CreateOrUpdateAsync(WaitUntil.Completed, applicationInsightsName, data)).Value
                ?? throw new InvalidOperationException($"Application Insights '{applicationInsightsName}' could not be created.");
        }

        var current = (await component.GetAsync()).Value
            ?? throw new InvalidOperationException($"Application Insights '{applicationInsightsName}' could not be read after provisioning.");

        if (current.Data.RetentionInDays != ApplicationInsightsRetentionInDays ||
            current.Data.SamplingPercentage != ApplicationInsightsSamplingPercentage)
        {
            _console.WriteProgress($"Configuring Application Insights '{applicationInsightsName}' for {ApplicationInsightsRetentionInDays} days retention and {ApplicationInsightsSamplingPercentage}% sampling.");
            current.Data.RetentionInDays = ApplicationInsightsRetentionInDays;
            current.Data.SamplingPercentage = ApplicationInsightsSamplingPercentage;
            component = (await components.CreateOrUpdateAsync(WaitUntil.Completed, applicationInsightsName, current.Data)).Value
                ?? throw new InvalidOperationException($"Application Insights '{applicationInsightsName}' could not be configured.");
            current = (await component.GetAsync()).Value
                ?? throw new InvalidOperationException($"Application Insights '{applicationInsightsName}' could not be read after configuration.");
        }

        var connectionString = current.Data.ConnectionString
            ?? throw new InvalidOperationException($"Application Insights '{applicationInsightsName}' did not return a connection string.");

        var currentWorkspace = (await workspace.GetAsync()).Value
            ?? throw new InvalidOperationException($"Log Analytics workspace '{workspaceName}' could not be read after provisioning.");
        var workspaceId = currentWorkspace.Data.CustomerId.ToString();
        if (!Guid.TryParse(workspaceId, out var parsedWorkspaceId) || parsedWorkspaceId == Guid.Empty)
        {
            throw new InvalidOperationException($"Log Analytics workspace '{workspaceName}' did not return a valid workspace ID.");
        }

        return new ApplicationInsightsProvisionedValues(
            connectionString,
            workspaceId,
            current.Id.ToString(),
            workspace.Id.ToString());
    }

    private async Task GetOrCreateOperationsWorkbookAsync(
        ResourceGroupResource resourceGroup,
        string region,
        string applicationInsightsResourceId,
        string workspaceResourceId,
        string environmentPrefix)
    {
        var workbookDisplayName = OraklLearnOperationsWorkbook.CreateDisplayName(environmentPrefix);
        var serializedData = OraklLearnOperationsWorkbook.CreateSerializedData(
            applicationInsightsResourceId,
            workspaceResourceId,
            environmentPrefix);
        var workbooks = resourceGroup.GetApplicationInsightsWorkbooks();
        var existing = await workbooks.GetIfExistsAsync(
            OraklLearnOperationsWorkbook.ResourceName,
            canFetchContent: true);

        if (existing.HasValue)
        {
            var current = existing.Value
                ?? throw new InvalidOperationException("The OraklLearn operations workbook could not be loaded.");
            var sourceIsCurrent = string.Equals(
                current.Data.SourceId?.ToString(),
                applicationInsightsResourceId,
                StringComparison.OrdinalIgnoreCase);

            if (sourceIsCurrent &&
                string.Equals(current.Data.DisplayName, workbookDisplayName, StringComparison.Ordinal) &&
                string.Equals(current.Data.Version, OraklLearnOperationsWorkbook.Version, StringComparison.Ordinal) &&
                string.Equals(current.Data.Category, "workbook", StringComparison.OrdinalIgnoreCase) &&
                current.Data.Kind == WorkbookSharedTypeKind.Shared &&
                OraklLearnOperationsWorkbook.HasExpectedContent(current.Data.SerializedData, serializedData))
            {
                _console.WriteProgress($"Reusing OraklLearn operations workbook '{workbookDisplayName}'.");
                return;
            }

            _console.WriteProgress($"Updating OraklLearn operations workbook '{workbookDisplayName}'.");
        }
        else
        {
            _console.WriteProgress($"Creating OraklLearn operations workbook '{workbookDisplayName}'.");
        }

        var workbook = new ApplicationInsightsWorkbookData(region)
        {
            DisplayName = workbookDisplayName,
            SerializedData = serializedData,
            Version = OraklLearnOperationsWorkbook.Version,
            Category = "workbook",
            SourceId = new ResourceIdentifier(applicationInsightsResourceId),
            Kind = WorkbookSharedTypeKind.Shared,
        };

        var operation = await workbooks.CreateOrUpdateAsync(
            WaitUntil.Completed,
            OraklLearnOperationsWorkbook.ResourceName,
            workbook,
            applicationInsightsResourceId);
        var provisionedWorkbook = operation.Value
            ?? throw new InvalidOperationException("The OraklLearn operations workbook could not be created or updated.");
        _console.WriteSuccess(
            $"OraklLearn operations workbook is available at " +
            $"https://portal.azure.com/#resource{provisionedWorkbook.Id}");
    }

    private async Task<OperationalInsightsWorkspaceResource> GetOrCreateLogAnalyticsWorkspaceAsync(
        ResourceGroupResource resourceGroup,
        string workspaceName,
        string region)
    {
        var workspaces = resourceGroup.GetOperationalInsightsWorkspaces();
        var existing = await workspaces.GetIfExistsAsync(workspaceName);
        if (existing.HasValue)
        {
            _console.WriteProgress($"Reusing Log Analytics workspace '{workspaceName}'.");
            var workspace = existing.Value
                ?? throw new InvalidOperationException($"Log Analytics workspace '{workspaceName}' could not be loaded.");
            var current = (await workspace.GetAsync()).Value
                ?? throw new InvalidOperationException($"Log Analytics workspace '{workspaceName}' could not be loaded.");

            if (current.Data.RetentionInDays != ApplicationInsightsRetentionInDays)
            {
                _console.WriteProgress($"Configuring Log Analytics workspace '{workspaceName}' for {ApplicationInsightsRetentionInDays} days retention.");
                workspace = (await workspace.UpdateAsync(new OperationalInsightsWorkspacePatch
                {
                    RetentionInDays = ApplicationInsightsRetentionInDays,
                })).Value
                    ?? throw new InvalidOperationException($"Log Analytics workspace '{workspaceName}' could not be configured.");
            }

            return workspace;
        }

        _console.WriteProgress($"Creating Log Analytics workspace '{workspaceName}'.");
        var data = new OperationalInsightsWorkspaceData(region)
        {
            Sku = new OperationalInsightsWorkspaceSku(OperationalInsightsWorkspaceSkuName.PerGB2018),
            RetentionInDays = ApplicationInsightsRetentionInDays,
        };
        return (await workspaces.CreateOrUpdateAsync(WaitUntil.Completed, workspaceName, data)).Value;
    }
}
