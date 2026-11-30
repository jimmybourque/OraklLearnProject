using OraklLearnCli.Azure;
using System.Diagnostics;

InteractionLogger? logger = null;
var console = new ProvisioningConsole();
CommandLineOptions commandLine;

try
{
    commandLine = CommandLineOptions.Parse(args);
}
catch (ArgumentException exception)
{
    Console.Error.WriteLine($"Error: {exception.Message}");
    Console.Error.WriteLine();
    CommandLineOptions.WriteHelp(Console.Error);
    return 1;
}

if (commandLine.ShowHelp)
{
    CommandLineOptions.WriteHelp(Console.Out);
    return 0;
}

try
{
    var executionDirectory = Directory.GetCurrentDirectory();
    var workingDirectory = ArtifactWorkingDirectoryLocator.Find(executionDirectory);
    var repositoryRoot = RepositoryRootLocator.Find(workingDirectory);
    // Reuse an existing .generated-config directory found in a parent. If
    // there is none, generate artifacts beneath the execution directory.
    Directory.SetCurrentDirectory(workingDirectory);
    var settings = OraklLearnCliSettings.Load();
    console.SilentDefaults = commandLine.Silent;
    var generatedConfigurationDirectory = Path.GetFullPath(
        Path.Combine(workingDirectory, ArtifactDirectory.RootDirectoryName));
    var artifactInputSubdirectories = UserInputStore.FindOutputSubdirectories(workingDirectory);
    var detectedArtifactSubdirectory = artifactInputSubdirectories.Count == 1
        ? artifactInputSubdirectories[0]
        : null;
    var applicationVersion = typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "unknown";

    console.WriteHeader("OraklLearn Azure provisioning");
    console.WriteStartupBanner(
        applicationVersion,
        generatedConfigurationDirectory,
        GetArtifactInputsStatus(commandLine.OutputSubdirectory, artifactInputSubdirectories));
    var dockerDeploymentPrompter = new DockerComposeDeploymentPrompter(console);
    var dockerImageDefaults = UserInputStore.LoadDockerImageDefaults(
        workingDirectory,
        commandLine.OutputSubdirectory);
    var dockerImageArtifactsSubdirectory = commandLine.OutputSubdirectory
        ?? dockerImageDefaults.OutputSubdirectory
        ?? detectedArtifactSubdirectory;
    var dockerImageArtifactsDirectory = dockerImageArtifactsSubdirectory is null
        ? null
        : ArtifactDirectory.GetPath(workingDirectory, dockerImageArtifactsSubdirectory);
    var dockerDeploymentPlan = await dockerDeploymentPrompter.CollectPlanAsync(
        dockerImageDefaults,
        dockerImageArtifactsDirectory is null
            ? null
            : accessToken => UserInputStore.SaveDockerHubOrganizationAccessToken(
                dockerImageArtifactsDirectory,
                accessToken,
                console));
    if (console.SilentDefaults)
    {
        console.WriteProgress("Silent mode enabled: saved values are applied automatically; values missing from saved inputs remain interactive.");
    }

    if (!dockerDeploymentPlan.GenerateArtifacts)
    {
        if (!dockerDeploymentPlan.BuildImages && !dockerDeploymentPlan.PullImages && !dockerDeploymentPlan.PushImages && !dockerDeploymentPlan.DeployServices)
        {
            console.WriteSuccess("No configuration artifacts, Docker build, image publication, or Docker deployment were selected. Exiting.");
            console.WritePhaseTimingSummary(new ProvisioningPhaseDurations(null, null, null));
            return 0;
        }

        var existingArtifactsSubdirectory = ProvisioningRequestPrompter.CollectOutputSubdirectory(
            console,
            detectedArtifactSubdirectory,
            commandLine.OutputSubdirectory);
        var existingArtifactsDirectory = ArtifactDirectory.GetPath(workingDirectory, existingArtifactsSubdirectory);
        logger = InteractionLogger.Create(existingArtifactsDirectory);
        console.AttachLogger(logger);
        logger.Write($"Using existing artifacts subdirectory: {existingArtifactsSubdirectory}");
        var existingSavedInputs = UserInputStore.Load(existingArtifactsDirectory, console);
        var existingImagePublicationSettings = dockerDeploymentPlan.ImageSettings;
        if (existingImagePublicationSettings is not null)
        {
            UserInputStore.SaveDockerImagePublicationSettings(existingArtifactsDirectory, existingImagePublicationSettings, console);
        }

        var existingDockerComposePath = Path.Combine(existingArtifactsDirectory, "docker-compose.yml");
        if (!File.Exists(existingDockerComposePath))
        {
            throw new InvalidOperationException(
                $"Docker Compose file '{existingDockerComposePath}' was not found. Generate configuration artifacts before building or deploying.");
        }

        var existingDockerDeployment = await dockerDeploymentPrompter
            .OfferAsync(
                existingDockerComposePath,
                dockerDeploymentPlan,
                GetSavedPortalUrls(existingArtifactsDirectory, console),
                existingImagePublicationSettings,
                accessToken => UserInputStore.SaveDockerHubOrganizationAccessToken(
                    existingArtifactsDirectory,
                    accessToken,
                    console));
        console.WriteDockerComposeDeploymentResult(existingDockerDeployment);
        console.WriteSuccess("Docker-only run completed.");
        console.WritePhaseTimingSummary(new ProvisioningPhaseDurations(
            ConfigurationArtifactsGeneration: null,
            DockerImageBuild: existingDockerDeployment.BuildDuration,
            DockerComposeDeployment: existingDockerDeployment.DeploymentDuration));
        logger.Write("Docker-only session completed successfully.");
        return 0;
    }

    UserInputStore.SanitizeLegacyCache(workingDirectory, console);
    var outputSubdirectory = ProvisioningRequestPrompter.CollectOutputSubdirectory(
        console,
        detectedArtifactSubdirectory,
        commandLine.OutputSubdirectory);
    var outputDirectory = ArtifactDirectory.GetPath(workingDirectory, outputSubdirectory);
    logger = InteractionLogger.Create(outputDirectory);
    console.AttachLogger(logger);
    logger.Write($"Artifacts subdirectory selected: {outputSubdirectory}");
    var savedInputs = UserInputStore.Load(outputDirectory, console);
    var imagePublicationSettings = dockerDeploymentPlan.ImageSettings;
    if (imagePublicationSettings is not null)
    {
        UserInputStore.SaveDockerImagePublicationSettings(outputDirectory, imagePublicationSettings, console);
        savedInputs = savedInputs with
        {
            DockerImagePrefix = imagePublicationSettings.ImagePrefix,
            DockerImageTag = imagePublicationSettings.ImageTag,
        };
    }
    if (console.SilentDefaults)
    {
        console.WriteSilentPersistedValues(savedInputs);
    }
    AzureCliAuthenticator.ConfirmSubscriptionOwnerRole(console);
    await AzureCliAuthenticator.AuthenticateAsync(console);
    var activeTenantId = await AzureCliAuthenticator.GetActiveTenantIdAsync();
    var subscriptions = await AzureCliAuthenticator.GetEnabledSubscriptionsAsync();
    var activeTenantSubscriptions = subscriptions
        .Where(candidate => string.Equals(candidate.TenantId, activeTenantId, StringComparison.OrdinalIgnoreCase))
        .ToArray();
    if (activeTenantSubscriptions.Length == 0)
    {
        throw new InvalidOperationException(
            "The active Azure CLI account has no enabled subscriptions. Use 'az account set' to select an enabled subscription, then try again.");
    }

    console.WriteProgress($"Using the active Azure CLI tenant: {activeTenantId}.");
    var subscription = console.ReadSubscription(activeTenantSubscriptions, savedInputs.SubscriptionId);
    UserInputStore.SaveSubscriptionSelection(outputDirectory, subscription, outputSubdirectory, console);
    var credential = await AzureCliAuthenticator.GetCredentialAsync(subscription, console);
    var entraRegistrationOptions = EntraApplicationRegistrationPrompter.Collect(console, savedInputs);
    var entraApplications = await new EntraApplicationProvisioner(credential, console).ProvisionAsync(
        entraRegistrationOptions,
        subscription.TenantId ?? activeTenantId,
        savedInputs);
    await AzureCliAuthenticator.EnsureResourceProvidersRegisteredAsync(console);
    var request = ProvisioningRequestPrompter.Collect(console, subscription, savedInputs, outputSubdirectory);

    var provisioner = new AzureInfrastructureProvisioner(credential, console);
    var azure = await provisioner.ProvisionAsync(request);
    var initialAdminAccount = await new InitialAdminAccountProvisioner(
        credential,
        console,
        settings.InitialAdministrator).EnsureAsync(
        request.StorageAccountName,
        azure.StorageAccountKey,
        subscription.TenantId ?? activeTenantId,
        savedInputs);

    var administratorUserPrincipalName = initialAdminAccount.Account?.UserId ?? savedInputs.AdminUserId;
    if (string.IsNullOrWhiteSpace(administratorUserPrincipalName))
    {
        console.WriteSection(
            "Application registration administrator",
            "Provide the administrator's Microsoft Entra user principal name (UPN). It will be added as an owner of both OraklLearn app registrations.");
        administratorUserPrincipalName = console.ReadRequired("Administrator user ID (UPN)");
    }

    await new EntraApplicationProvisioner(credential, console).EnsureAdministratorOwnershipAsync(
        entraApplications,
        administratorUserPrincipalName);

    var manual = ManualConfigurationPrompter.Collect(console, request, azure, savedInputs, entraApplications, settings, repositoryRoot);
    await provisioner.ProvisionOperationsWorkbookAsync(
        request,
        azure,
        entraRegistrationOptions.Prefix);
    await new EntraApplicationProvisioner(credential, console).ConfigureFrontendRedirectUrisAsync(
        entraApplications,
        manual.UserCallbackPath,
        manual.AdminCallbackPath);
    UserInputStore.Save(
        subscription,
        request,
        manual,
        savedInputs,
        initialAdminAccount,
        administratorUserPrincipalName,
        entraRegistrationOptions,
        entraApplications,
        azure,
        console);
    TimeSpan? configurationArtifactsGenerationDuration = null;
    if (dockerDeploymentPlan.GenerateArtifacts)
    {
        var configurationArtifactsStopwatch = Stopwatch.StartNew();
        outputDirectory = new ConfigurationArtifactsWriter(repositoryRoot, console, settings)
            .Write(request, azure, manual);
        configurationArtifactsStopwatch.Stop();
        configurationArtifactsGenerationDuration = configurationArtifactsStopwatch.Elapsed;

        console.WriteDeploymentSummary(request, azure, outputDirectory, initialAdminAccount, entraApplications);
    }
    else
    {
        console.WriteProgress("Configuration artifact generation was skipped; any selected Docker action will use the existing artifacts directory.");
    }

    DockerComposeDeploymentResult? dockerDeployment = null;
    if (dockerDeploymentPlan.BuildImages || dockerDeploymentPlan.PullImages || dockerDeploymentPlan.DeployServices)
    {
        var dockerComposePath = Path.Combine(outputDirectory, "docker-compose.yml");
        if (!File.Exists(dockerComposePath))
        {
            throw new InvalidOperationException(
                $"Docker Compose file '{dockerComposePath}' was not found. Generate configuration artifacts before building or deploying.");
        }

        dockerDeployment = await dockerDeploymentPrompter.OfferAsync(
            dockerComposePath,
            dockerDeploymentPlan,
            [manual.PublicUrlUser, manual.PublicUrlAdmin],
            imagePublicationSettings,
            accessToken => UserInputStore.SaveDockerHubOrganizationAccessToken(
                outputDirectory,
                accessToken,
                console));
        console.WriteDockerComposeDeploymentResult(dockerDeployment);

        if (!dockerDeployment.DeploymentCompleted && dockerDeploymentPlan.DeployServices)
        {
            console.WriteWarning(
                "Azure provisioning completed, but Docker Compose deployment did not run. " +
                "Resolve the Docker prerequisite shown above, then rerun the Docker deployment.");
        }
    }

    console.WriteSuccess(dockerDeploymentPlan.GenerateArtifacts
        ? $"Provisioning completed. Configuration files were written to '{outputDirectory}'."
        : "Provisioning completed.");
    console.WritePhaseTimingSummary(new ProvisioningPhaseDurations(
        ConfigurationArtifactsGeneration: configurationArtifactsGenerationDuration,
        DockerImageBuild: dockerDeployment?.BuildDuration,
        DockerComposeDeployment: dockerDeployment?.DeploymentDuration));
    logger.Write("Session completed successfully.");
    return 0;
}

catch (OperationCanceledException)
{
    logger?.Write("Session cancelled.");
    console.WriteError("Provisioning was cancelled.");
    return 1;
}
catch (Exception exception)
{
    logger?.Write($"Session failed: {exception.Message}");
    console.WriteError($"Provisioning failed: {exception.Message}");
    return 1;
}

static IReadOnlyList<string>? GetSavedPortalUrls(string artifactsDirectory, ProvisioningConsole console)
{
    var savedInputs = UserInputStore.Load(artifactsDirectory, console);
    return string.IsNullOrWhiteSpace(savedInputs.PublicUrlUser) || string.IsNullOrWhiteSpace(savedInputs.PublicUrlAdmin)
        ? null
        : [savedInputs.PublicUrlUser, savedInputs.PublicUrlAdmin];
}

static string GetArtifactInputsStatus(string? requestedSubdirectory, IReadOnlyList<string> detectedSubdirectories)
{
    if (!string.IsNullOrWhiteSpace(requestedSubdirectory))
    {
        return detectedSubdirectories.Contains(requestedSubdirectory, StringComparer.OrdinalIgnoreCase)
            ? $"Artifact inputs found: {requestedSubdirectory}"
            : $"Artifact inputs not found for: {requestedSubdirectory}";
    }

    return detectedSubdirectories.Count switch
    {
        0 => "No artifact inputs found.",
        1 => $"Artifact inputs found: {detectedSubdirectories[0]}",
        _ => $"Multiple artifact inputs found: {string.Join(", ", detectedSubdirectories)}. Specify -artifacts <folder>.",
    };
}

