using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace OraklLearnCli.Azure;

/// <summary>
/// Offers the operator an explicit, interactive Docker Compose build and
/// deployment after provisioning has completed.
/// </summary>
internal sealed class DockerComposeDeploymentPrompter
{
    private static readonly string[] OraklLearnImageNames =
    [
        "orakllearn.api",
        "orakllearn.adminapi",
        "orakllearn.generator",
        "orakllearn.indexer",
        "orakllearn.catalog",
    ];

    private readonly ProvisioningConsole _console;

    public DockerComposeDeploymentPrompter(ProvisioningConsole console)
    {
        _console = console;
    }

    public async Task<DockerComposeDeploymentPlan> CollectPlanAsync(
        SavedUserInputs savedInputs,
        Action<string>? persistDockerHubOrganizationAccessToken = null)
    {
        _console.WriteSection(
            "Provisioning plan",
            "Choose whether this run should generate configuration artifacts, build Docker images, and deploy Docker services.");

        var generateArtifacts = _console.ReadYesNo("Generate new configuration artifacts (y/n)", defaultValue: true);
        _console.WriteProgress("Image action: 1 = build images, 2 = download a version.");
        DockerImageAction imageAction;
        while (true)
        {
            var selection = _console.ReadRequired(
                "Image action (1 = build, 2 = official version)",
                "1",
                acceptSilentDefault: false);
            if (selection is "1" or "2")
            {
                imageAction = selection switch
                {
                    "1" => DockerImageAction.Build,
                    _ => DockerImageAction.PullVersion,
                };
                break;
            }

            _console.WriteWarning("Enter 1 or 2.");
        }

        var pushImages = imageAction == DockerImageAction.Build && _console.ReadYesNo(
            "Push built Docker images to Docker Hub (y/n)",
            defaultValue: false);
        var plan = new DockerComposeDeploymentPlan(generateArtifacts, imageAction, pushImages, DeployServices: false, ImageSettings: null);
        var imageSettings = await CollectDockerImagePublicationSettingsAsync(
            plan,
            savedInputs,
            persistDockerHubOrganizationAccessToken);
        return plan with
        {
            ImageSettings = imageSettings,
            DeployServices = CollectDeployServices(),
        };
    }

    public bool CollectDeployServices() => _console.ReadYesNo(
        "Deploy Docker services (y/n)",
        defaultValue: true);

    public async Task<DockerImagePublicationSettings?> CollectDockerImagePublicationSettingsAsync(
        DockerComposeDeploymentPlan plan,
        SavedUserInputs savedInputs,
        Action<string>? persistDockerHubOrganizationAccessToken = null)
    {
        if (!plan.BuildImages && !plan.PullImages && !plan.PushImages)
        {
            return null;
        }

        _console.WriteSection(
            "Docker image version",
            "Choose the Docker Hub namespace and the common version tag for the images to build or publish.");
        var imagePrefix = plan.PullImages
            ? "jbtievolution"
            : savedInputs.DockerImagePrefix ?? "jbtievolution";
        IReadOnlyList<string>? availableTags = null;
        string? organizationAccessToken = null;
        if (plan.PullImages)
        {
            organizationAccessToken = _console.ReadSecret(
                "Docker Hub organization access token",
                savedInputs.DockerHubOrganizationAccessToken,
                comment: "Provide a read-only Organization Access Token for the Docker Hub namespace.");
            persistDockerHubOrganizationAccessToken?.Invoke(organizationAccessToken!);
            while (true)
            {
                try
                {
                    availableTags = await GetDockerHubTagsAsync(imagePrefix, organizationAccessToken!);
                    break;
                }
                catch (HttpRequestException exception) when (exception.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    _console.WriteWarning(
                        "Docker Hub rejected the access token saved in artifacts-inputs.json. " +
                        "Enter a valid token with read access to the OraklLearn repositories.");
                    organizationAccessToken = _console.ReadSecret(
                        "New Docker Hub organization access token",
                        comment: "The replacement token will be saved and Docker Hub will be queried again.");
                    persistDockerHubOrganizationAccessToken?.Invoke(organizationAccessToken);
                }
            }

            availableTags = availableTags
                .Where(DockerImageTag.IsVersionWithOptionalReleaseChannel)
                .ToArray();
            if (availableTags.Count == 0)
            {
                throw new InvalidOperationException("Docker Hub did not provide an official semantic version.");
            }
            _console.WriteProgress($"Available Docker Hub versions for {imagePrefix}/OraklLearn: {string.Join(", ", availableTags)}");
        }

        var proposedTag = plan.BuildImages
            ? DockerImageTag.IncrementPatchOrDefault(savedInputs.DockerImageTag)
            : availableTags![0];
        string imageTag;
        do
        {
            imageTag = _console.ReadRequired(
                "Docker image tag",
                proposedTag,
                comment: "Press ENTER to confirm the proposed version. The same tag is required for every image.",
                acceptSilentDefault: false);
            if (availableTags is null && !DockerImageTag.IsThreePartVersion(imageTag))
            {
                _console.WriteWarning("Use a version in MAJOR.MINOR.PATCH format, for example 1.4.0.");
                continue;
            }

            if (availableTags is null || availableTags.Contains(imageTag, StringComparer.OrdinalIgnoreCase))
            {
                break;
            }

            _console.WriteWarning("Choose one of the versions listed from Docker Hub.");
        }
        while (true);

        DockerReleaseChannel? releaseChannel = null;
        if (plan.BuildImages)
        {
            while (true)
            {
                var channel = _console.ReadRequired(
                    "Release channel (stable or preview)",
                    "preview",
                    comment: "The selected channel becomes an additional tag such as 1.4.0-stable.",
                    acceptSilentDefault: false);
                if (Enum.TryParse<DockerReleaseChannel>(channel, ignoreCase: true, out var parsedChannel))
                {
                    releaseChannel = parsedChannel;
                    break;
                }

                _console.WriteWarning("Enter stable or preview.");
            }
        }

        if (releaseChannel is { } selectedChannel)
        {
            imageTag = $"{imageTag}-{selectedChannel.ToString().ToLowerInvariant()}";
        }

        return new DockerImagePublicationSettings(
            imagePrefix,
            imageTag,
            releaseChannel,
            plan.PullImages ? organizationAccessToken : null);
    }

    public async Task<DockerComposeDeploymentResult> OfferAsync(
        string dockerComposePath,
        DockerComposeDeploymentPlan plan,
        IReadOnlyList<string>? siteUrls = null,
        DockerImagePublicationSettings? imagePublicationSettings = null,
        Action<string>? persistDockerHubOrganizationAccessToken = null)
    {
        TimeSpan? buildDuration = null;
        TimeSpan? deploymentDuration = null;

        _console.WriteSection(
            "Docker Compose deployment",
            "The generated Docker Compose file is ready. Docker commands will follow the plan selected at the start of provisioning.");
        if (!plan.BuildImages && !plan.PullImages && !plan.PushImages && !plan.DeployServices)
        {
            _console.WriteProgress("Docker Compose build, image publication, and deployment were skipped.");
            return DockerComposeDeploymentResult.NotRun;
        }

        if (!await IsDockerAccessibleLocallyAsync())
        {
            return DockerComposeDeploymentResult.NotRun;
        }

        if (!await EnsureWindowsContainersAsync())
        {
            return DockerComposeDeploymentResult.NotRun;
        }

        if (plan.BuildImages && !await EnsureGoogleDnsAsync())
        {
            return DockerComposeDeploymentResult.NotRun;
        }

        if (plan.BuildImages)
        {
            EnsureComposeBuildVersionIsConfigured(dockerComposePath);
            var buildStopwatch = Stopwatch.StartNew();
            await RunDockerComposeAsync(dockerComposePath, imagePublicationSettings, "build");
            buildStopwatch.Stop();
            buildDuration = buildStopwatch.Elapsed;
            _console.WriteSuccess("Docker Compose build completed.");

            if (imagePublicationSettings?.ReleaseChannel is not null && !plan.PushImages)
            {
                await TagImagesForReleaseChannelAsync(dockerComposePath, imagePublicationSettings);
            }

        }
        else
        {
            var imageSettings = imagePublicationSettings
                ?? throw new InvalidOperationException("Docker image settings are required when downloading images.");
            await PullImagesIfMissingAsync(
                dockerComposePath,
                imageSettings,
                persistDockerHubOrganizationAccessToken);
        }

        if (plan.PushImages)
        {
            var publicationSettings = imagePublicationSettings
                ?? throw new InvalidOperationException("Docker Hub publication settings are required when pushing images.");
            await PushImagesAsync(dockerComposePath, publicationSettings);
        }

        if (!plan.DeployServices)
        {
            _console.WriteProgress("Docker Compose deployment was skipped.");
            return new DockerComposeDeploymentResult(
                BuildCompleted: plan.BuildImages,
                DeploymentCompleted: false,
                RemovedContainerCount: 0,
                BuildDuration: buildDuration,
                DeploymentDuration: deploymentDuration);
        }

        var deploymentStopwatch = Stopwatch.StartNew();
        var existingContainerCount = await DeployComposeWithHnsRecoveryAsync(dockerComposePath, imagePublicationSettings);
        deploymentStopwatch.Stop();
        deploymentDuration = deploymentStopwatch.Elapsed;
        _console.WriteSuccess("Docker Compose deployment completed.");

        var portalRecoveryRestartOffered = false;
        string? userPortalUrl = null;
        if (siteUrls is { Count: > 0 })
        {
            portalRecoveryRestartOffered = !await VerifySitesAsync(siteUrls, url => userPortalUrl = url);
        }

        if (!portalRecoveryRestartOffered)
        {
            OfferInitialDeploymentRestart(existingContainerCount);
        }

        if (userPortalUrl is not null)
        {
            Process.Start(new ProcessStartInfo(userPortalUrl) { UseShellExecute = true });
            if (portalRecoveryRestartOffered)
            {
                _console.WriteProgress("The user portal was opened in the default browser, but portal availability could not be verified.");
            }
            else
            {
                _console.WriteSuccess("The user portal was opened in the default browser; the admin portal was validated as accessible.");
            }
        }

        return new DockerComposeDeploymentResult(
            BuildCompleted: plan.BuildImages,
            DeploymentCompleted: true,
            RemovedContainerCount: existingContainerCount,
            BuildDuration: buildDuration,
            DeploymentDuration: deploymentDuration);
    }

    private void OfferInitialDeploymentRestart(int existingContainerCount)
    {
        if (existingContainerCount != 0)
        {
            return;
        }

        if (!_console.ReadYesNo(
                "Restart this computer now (y/n)",
                defaultValue: false,
                comment: "Because Docker network configuration was changed, the application may not work correctly until the Windows network stack has restarted."))
        {
            _console.WriteProgress("Windows restart was skipped. Restart the computer later if it is required.");
            return;
        }

        _console.WriteProgress("Restarting Windows to complete the first deployment.");
        Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 0") { UseShellExecute = true });
    }

    private async Task<int> DeployComposeWithHnsRecoveryAsync(
        string dockerComposePath,
        DockerImagePublicationSettings? imagePublicationSettings)
    {
        for (var deploymentAttempt = 0; deploymentAttempt < 2; deploymentAttempt++)
        {
            try
            {
                var existingContainerCount = await GetExistingContainerCountAsync(dockerComposePath);
                _console.WriteProgress(existingContainerCount > 0
                    ? $"Updating the existing Docker Compose deployment ({existingContainerCount} container(s))."
                    : "No existing Docker Compose deployment was found; creating it.");
                await RunDockerComposeAsync(
                    dockerComposePath,
                    imagePublicationSettings,
                    TimeSpan.FromMinutes(2),
                    "up",
                    "--detach",
                    "--force-recreate");
                await WaitForComposeServicesAsync(dockerComposePath, TimeSpan.FromMinutes(3));
                return existingContainerCount;
            }
            catch (InvalidOperationException exception) when (
                DockerFailureClassifier.IsHnsNetworkFailure(exception.Message) && deploymentAttempt == 0)
            {
                await RecoverFromHnsFailureAsync(exception);
            }
            catch (InvalidOperationException exception) when (DockerFailureClassifier.IsHnsNetworkFailure(exception.Message))
            {
                throw new InvalidOperationException(
                    "Docker Compose still cannot create its Windows network after the confirmed Docker Desktop restart. " +
                    "Do not use a global network prune. Check Docker Desktop diagnostics and the HNS service, then rerun this deployment. " +
                    $"Original error: {exception.Message}",
                    exception);
            }
        }

        throw new InvalidOperationException("Docker Compose deployment did not complete.");
    }

    private async Task RecoverFromHnsFailureAsync(InvalidOperationException exception)
    {
        var failureDescription = DockerFailureClassifier.IsHnsNetworkConflict(exception.Message)
            ? "a stale Windows network object already exists"
            : "the Windows Host Networking Service reported a network error";
        _console.WriteWarning(
            $"Docker Compose could not create or remove its network because {failureDescription}. " +
            "Restart Docker Desktop manually, then ol can retry this project once.");
        if (!_console.ReadYesNo("Has Docker Desktop been restarted and is the Windows engine ready (y/n)", defaultValue: false))
        {
            throw new InvalidOperationException(
                "Docker Compose could not prepare its Windows network. Restart Docker Desktop manually, then rerun the deployment.",
                exception);
        }

        await WaitForWindowsDockerEngineAsync(TimeSpan.FromMinutes(2));
        _console.WriteProgress("Docker Desktop is ready. Retrying the Compose cleanup and deployment once.");
    }

    /// <summary>
    /// Runs the portal smoke test and returns the user portal URL after both
    /// endpoints respond successfully. Docker Desktop is not restarted after a normal
    /// deployment; a Windows restart can only be requested after the first
    /// successful deployment.
    /// </summary>
    private async Task<bool> VerifySitesAsync(IReadOnlyList<string> siteUrls, Action<string> setUserPortalUrl)
    {
        var validSiteUrls = siteUrls
            .Where(url => Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                          (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (validSiteUrls.Length < 2)
        {
            _console.WriteWarning("Portal smoke test and browser launch were skipped because both portal URLs are required.");
            return true;
        }

        _console.WriteProgress("Waiting for both OraklLearn portals to become available.");
        var userPortalUrl = BuildUserPortalPromoUrl(validSiteUrls[0]);
        try
        {
            await WaitForSitesAsync(validSiteUrls, TimeSpan.FromMinutes(2));
        }
        catch (InvalidOperationException exception) when (exception.Message.StartsWith("Portal smoke test timed out.", StringComparison.Ordinal))
        {
            _console.WriteWarning(
                "The OraklLearn portals did not become available after Docker Compose started. " +
                "A Windows restart may be required to restore the Docker network configuration.");
            _console.WriteProgress($"After Docker Desktop and the OraklLearn services have started, open the user portal: {userPortalUrl}");
            if (!OfferWindowsRestartForPortalRecovery())
            {
                setUserPortalUrl(userPortalUrl);
            }
            return false;
        }

        _console.WriteSuccess("Portal smoke test passed for both OraklLearn sites.");
        setUserPortalUrl(userPortalUrl);
        return true;
    }

    private bool OfferWindowsRestartForPortalRecovery()
    {
        if (!_console.ReadYesNo(
                "Restart this computer now to restore the Windows network stack (y/n)",
                defaultValue: false,
                comment: "Docker network configuration may require a Windows restart before the OraklLearn portals can respond."))
        {
            _console.WriteProgress("Windows restart was skipped. The user portal will now open; restart the computer and start Docker Desktop later if required.");
            return false;
        }

        _console.WriteProgress("Restarting Windows so the Docker and Windows network configuration can be restored.");
        Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 0") { UseShellExecute = true });
        return true;
    }

    private static string BuildUserPortalPromoUrl(string siteUrl)
    {
        var uri = new Uri(siteUrl, UriKind.Absolute);
        var builder = new UriBuilder(uri)
        {
            Path = "/docs/index.html"
        };
        return builder.Uri.AbsoluteUri;
    }

    private static async Task WaitForSitesAsync(IReadOnlyList<string> siteUrls, TimeSpan timeout)
    {
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(5)
        };
        var deadline = DateTime.UtcNow + timeout;
        var unavailable = siteUrls.ToArray();
        while (DateTime.UtcNow < deadline)
        {
            unavailable = (await Task.WhenAll(siteUrls.Select(async url =>
            {
                try
                {
                    using var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead);
                    return ((int)response.StatusCode < (int)HttpStatusCode.BadRequest, url);
                }
                catch (HttpRequestException)
                {
                    return (false, url);
                }
                catch (TaskCanceledException)
                {
                    return (false, url);
                }
            })))
                .Where(result => !result.Item1)
                .Select(result => result.url)
                .ToArray();

            if (unavailable.Length == 0)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(5));
        }

        throw new InvalidOperationException(
            $"Portal smoke test timed out. The following URL(s) did not become accessible: {string.Join(", ", unavailable)}.");
    }

    /// <summary>
    /// Confirms that the Docker CLI can reach the Docker engine configured on
    /// this machine before attempting a build or a deployment.
    /// </summary>
    private async Task<bool> IsDockerAccessibleLocallyAsync()
    {
        while (true)
        {
            try
            {
                await GetDockerEngineTypeAsync();
                return true;
            }
            catch (InvalidOperationException exception)
            {
                _console.WriteError(
                    "Docker is not running or is not accessible on this machine. " +
                    "Docker Desktop must be running before the Docker Compose build can continue.");
                _console.WriteProgress($"Docker accessibility check: {exception.Message}");

                if (!_console.ReadYesNo(
                        "Is Docker Desktop running now? Press y to verify again, or n to not continue",
                        defaultValue: false))
                {
                    _console.WriteProgress("Docker Compose build was skipped because Docker Desktop is not available.");
                    return false;
                }
            }
        }
    }

    private Task RunDockerComposeAsync(
        string dockerComposePath,
        DockerImagePublicationSettings? imagePublicationSettings,
        params string[] command) =>
        RunDockerComposeAsync(dockerComposePath, imagePublicationSettings, commandTimeout: null, command);

    private async Task RunDockerComposeAsync(
        string dockerComposePath,
        DockerImagePublicationSettings? imagePublicationSettings,
        TimeSpan? commandTimeout,
        params string[] command)
    {
        _console.WriteProgress($"Running: {FormatDockerComposeCommand(dockerComposePath, command)}");

        var arguments = new List<string> { "compose", "-f", dockerComposePath };
        arguments.AddRange(command);
        await RunDockerCommandAsync(arguments, imagePublicationSettings, commandTimeout: commandTimeout);
    }

    private void EnsureComposeBuildVersionIsConfigured(string dockerComposePath)
    {
        var compose = File.ReadAllText(dockerComposePath);
        var dockerfileCount = Regex.Matches(compose, @"(?m)^\s*dockerfile:\s*.+$").Count;
        var buildVersionCount = Regex.Matches(compose, @"(?m)^\s*BUILD_VERSION:\s*\$\{ORAKLLEARN_IMAGE_TAG").Count;
        if (dockerfileCount == 0)
        {
            throw new InvalidOperationException(
                $"Docker Compose file '{dockerComposePath}' does not contain any Docker build definitions.");
        }

        if (buildVersionCount == dockerfileCount)
        {
            return;
        }

        if (buildVersionCount != 0)
        {
            throw new InvalidOperationException(
                "The generated Docker Compose file has incomplete version build arguments. " +
                "Generate configuration artifacts again before building images.");
        }

        var lineBreak = compose.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var updatedCompose = Regex.Replace(
            compose,
            @"(?m)^(\s*)dockerfile:\s*([^\r\n]+)$",
            match => $"{match.Groups[1].Value}dockerfile: {match.Groups[2].Value}{lineBreak}" +
                     $"{match.Groups[1].Value}args:{lineBreak}" +
                     $"{match.Groups[1].Value}  BUILD_VERSION: ${{ORAKLLEARN_IMAGE_TAG:-1.0.0}}");

        File.WriteAllText(dockerComposePath, updatedCompose);
        _console.WriteProgress(
            $"Updated existing Docker Compose artifact '{dockerComposePath}' to pass the selected image version to builds.");
    }

    private async Task<string> RunDockerComposeForOutputAsync(
        string dockerComposePath,
        TimeSpan commandTimeout,
        DockerImagePublicationSettings? imagePublicationSettings,
        params string[] command)
    {
        var arguments = new List<string> { "compose", "-f", dockerComposePath };
        arguments.AddRange(command);
        return await RunDockerCommandAsync(arguments, imagePublicationSettings, captureOutput: true, commandTimeout: commandTimeout);
    }

    private async Task PushImagesAsync(string dockerComposePath, DockerImagePublicationSettings settings)
    {
        _console.WriteProgress($"Pushing Docker Hub images with tag '{settings.ImageTag}'.");
        var versionedImages = await GetComposeImagesAsync(dockerComposePath, settings);
        await EnsureImagesExistLocallyAsync(versionedImages, settings);
        await RunDockerComposeAsync(dockerComposePath, settings, "push");

        if (settings.ReleaseChannel is not null)
        {
            await TagImagesForReleaseChannelAsync(versionedImages, settings, push: true);
        }

        _console.WriteSuccess(settings.ReleaseChannel is not null
            ? $"Docker Hub images were pushed with '{settings.ImageTag}' and '{GetReleaseChannelTags(settings)[0]}'."
            : "Docker Hub images were pushed with the selected tag.");
    }

    private async Task TagImagesForReleaseChannelAsync(string dockerComposePath, DockerImagePublicationSettings settings)
    {
        var images = await GetComposeImagesAsync(dockerComposePath, settings);
        await TagImagesForReleaseChannelAsync(images, settings, push: false);
        _console.WriteSuccess($"Built Docker images were also tagged as '{GetReleaseChannelTags(settings)[0]}' locally.");
    }

    private async Task TagImagesForReleaseChannelAsync(
        IReadOnlyList<string> versionedImages,
        DockerImagePublicationSettings settings,
        bool push)
    {
        foreach (var versionedImage in versionedImages)
        {
            foreach (var releaseChannelTag in GetReleaseChannelTags(settings))
            {
                var channelImage = DockerImageTag.ReplaceTag(versionedImage, releaseChannelTag);
                await RunDockerCommandAsync(["tag", versionedImage, channelImage], settings);
                if (push)
                {
                    await RunDockerCommandAsync(["push", channelImage], settings);
                }
            }
        }
    }

    private static string[] GetReleaseChannelTags(DockerImagePublicationSettings settings) =>
        settings.ReleaseChannel is { } releaseChannel
            ? [$"latest-{releaseChannel.ToString().ToLowerInvariant()}"]
            : throw new InvalidOperationException("A release channel is required to tag Docker images.");

    private async Task DisplayLocalImageTagsAsync(string imagePrefix)
    {
        _console.WriteProgress("Available local Docker image versions:");
        try
        {
            var output = await RunDockerCommandAsync(
                ["images", "--format", "{{.Repository}}|{{.Tag}}"],
                imagePublicationSettings: null,
                captureOutput: true);
            var tagsByRepository = output
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(line => line.Split('|', 2, StringSplitOptions.TrimEntries))
                .Where(parts => parts.Length == 2)
                .GroupBy(parts => parts[0], parts => parts[1], StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    group => group.Key,
                    group => group.OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase).ToArray(),
                    StringComparer.OrdinalIgnoreCase);

            foreach (var imageName in OraklLearnImageNames)
            {
                var repository = $"{imagePrefix}/{imageName}";
                var tags = tagsByRepository.GetValueOrDefault(repository, []);
                _console.WriteDockerOutput($"{repository}: {(tags.Length == 0 ? "no local version" : string.Join(", ", tags))}");
            }
        }
        catch (InvalidOperationException exception)
        {
            _console.WriteWarning($"Could not list local Docker images: {exception.Message}");
        }
    }

    private static async Task<IReadOnlyList<string>> GetDockerHubTagsAsync(string imagePrefix, string organizationAccessToken)
    {
        var imageNames = OraklLearnImageNames;
        using var client = new HttpClient();
        using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, "https://hub.docker.com/v2/auth/token")
        {
            Content = JsonContent.Create(new { identifier = imagePrefix, secret = organizationAccessToken }),
        };
        using var tokenResponse = await client.SendAsync(tokenRequest);
        tokenResponse.EnsureSuccessStatusCode();
        using var tokenDocument = JsonDocument.Parse(await tokenResponse.Content.ReadAsStreamAsync());
        var bearerToken = tokenDocument.RootElement.GetProperty("access_token").GetString()
            ?? throw new InvalidOperationException("Docker Hub did not return an API access token.");
        var tagSets = new List<HashSet<string>>();
        foreach (var imageName in imageNames)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://hub.docker.com/v2/namespaces/{imagePrefix}/repositories/{imageName}/tags?page_size=100");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);
            using var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            using var document = JsonDocument.Parse(await response.Content.ReadAsStreamAsync());
            tagSets.Add(document.RootElement.GetProperty("results")
                .EnumerateArray()
                .Select(tag => tag.GetProperty("name").GetString())
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Select(tag => tag!)
                .ToHashSet(StringComparer.OrdinalIgnoreCase));
        }

        var commonTags = tagSets.Skip(1).Aggregate(
            new HashSet<string>(tagSets[0], StringComparer.OrdinalIgnoreCase),
            (common, tags) =>
            {
                common.IntersectWith(tags);
                return common;
            });
        if (commonTags.Count == 0)
        {
            throw new InvalidOperationException($"No common OraklLearn image version was found under Docker Hub namespace '{imagePrefix}'.");
        }

        return commonTags.OrderByDescending(tag => tag, StringComparer.OrdinalIgnoreCase).ToArray();
    }


    private async Task<IReadOnlyList<string>> GetComposeImagesAsync(
        string dockerComposePath,
        DockerImagePublicationSettings settings)
    {
        var output = await RunDockerComposeForOutputAsync(
            dockerComposePath,
            TimeSpan.FromSeconds(30),
            settings,
            "config",
            "--images");
        return output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private async Task EnsureImagesExistLocallyAsync(
        IReadOnlyList<string> images,
        DockerImagePublicationSettings settings)
    {
        var missingImages = new List<string>();
        foreach (var image in images)
        {
            try
            {
                await RunDockerCommandAsync(["image", "inspect", image], settings, captureOutput: true);
            }
            catch (InvalidOperationException)
            {
                missingImages.Add(image);
            }
        }

        if (missingImages.Count > 0)
        {
            throw new InvalidOperationException(
                $"Cannot push Docker images because the following local image(s) do not exist for tag '{settings.ImageTag}': " +
                $"{string.Join(", ", missingImages)}. Build the images first or select a tag that is available locally.");
        }
    }

    private async Task PullImagesIfMissingAsync(
        string dockerComposePath,
        DockerImagePublicationSettings settings,
        Action<string>? persistDockerHubOrganizationAccessToken)
    {
        var images = await GetComposeImagesAsync(dockerComposePath, settings);
        var missingImages = new List<string>();
        foreach (var image in images)
        {
            try
            {
                await RunDockerCommandAsync(["image", "inspect", image], settings, captureOutput: true);
            }
            catch (InvalidOperationException)
            {
                missingImages.Add(image);
            }
        }

        if (missingImages.Count == 0)
        {
            _console.WriteProgress("The selected Docker images are already available locally.");
            return;
        }

        _console.WriteProgress($"Downloading {missingImages.Count} missing Docker image(s).");
        while (true)
        {
            try
            {
                await RunDockerComposeAsync(dockerComposePath, settings, "pull");
                return;
            }
            catch (InvalidOperationException exception) when (DockerFailureClassifier.IsDockerHubAccessDenied(exception.Message))
            {
                _console.WriteWarning(
                    "Docker Hub refused access to the selected OraklLearn images. " +
                    "The saved organization access token may be expired or may not have read access to this namespace.");

                if (!_console.ReadYesNo("Provide a new Docker Hub organization access token and retry (y/n)", defaultValue: true))
                {
                    throw new InvalidOperationException(
                        "Docker image download was cancelled because Docker Hub access was denied. " +
                        "Sign in with a Docker Hub organization access token that has read access, then rerun the deployment.",
                        exception);
                }

                var replacementToken = _console.ReadSecret(
                    "New Docker Hub organization access token",
                    comment: "The token is used only to sign Docker in and retry the image download.");
                await LoginToDockerHubAsync(settings.ImagePrefix, replacementToken);
                persistDockerHubOrganizationAccessToken?.Invoke(replacementToken);
            }
        }
    }

    private async Task LoginToDockerHubAsync(string organization, string accessToken)
    {
        _console.WriteProgress($"Signing Docker in to Docker Hub for namespace '{organization}'.");
        await RunDockerCommandAsync(
            ["login", "--username", organization, "--password-stdin"],
            imagePublicationSettings: null,
            standardInput: accessToken);
    }

    private async Task<int> GetExistingContainerCountAsync(string dockerComposePath)
    {
        var output = await RunDockerComposeForOutputAsync(
            dockerComposePath,
            TimeSpan.FromSeconds(30),
            imagePublicationSettings: null,
            "ps",
            "--all",
            "--quiet",
            "--orphans");
        return output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length;
    }

    private async Task WaitForComposeServicesAsync(string dockerComposePath, TimeSpan timeout)
    {
        var expectedServices = await GetComposeServicesAsync(dockerComposePath);
        var deadline = DateTime.UtcNow + timeout;
        var attempt = 0;
        string? lastStatus = null;

        while (DateTime.UtcNow < deadline)
        {
            var containers = await GetComposeContainerStatusesAsync(dockerComposePath);
            var nonReady = expectedServices
                .Select(service =>
                {
                    var serviceContainers = containers.Where(container =>
                        string.Equals(container.Service, service, StringComparison.OrdinalIgnoreCase)).ToArray();
                    return (service, serviceContainers);
                })
                .Where(entry => entry.serviceContainers.Length == 0 || entry.serviceContainers.Any(container => !container.IsReady))
                .ToArray();

            if (nonReady.Length == 0)
            {
                _console.WriteSuccess("All Docker Compose services are running and healthy.");
                return;
            }

            lastStatus = string.Join(
                "; ",
                nonReady.Select(entry => entry.serviceContainers.Length == 0
                    ? $"{entry.service}: container not created"
                    : $"{entry.service}: {string.Join(", ", entry.serviceContainers.Select(FormatContainerStatus))}"));
            attempt++;
            if (attempt % 5 == 0)
            {
                _console.WriteProgress($"Waiting for Docker Compose services ({attempt * 2} seconds): {lastStatus}");
            }

            await Task.Delay(TimeSpan.FromSeconds(2));
        }

        throw new InvalidOperationException(
            "Docker Compose started but not all services became ready within the expected time. " +
            $"Last service state: {lastStatus ?? "no Compose containers were reported"}. " +
            "Inspect the affected service with 'docker compose -f <compose-file> ps --all' and 'docker compose -f <compose-file> logs <service>'.");
    }

    private async Task<IReadOnlyList<string>> GetComposeServicesAsync(string dockerComposePath)
    {
        var output = await RunDockerComposeForOutputAsync(
            dockerComposePath,
            TimeSpan.FromSeconds(30),
            imagePublicationSettings: null,
            "config",
            "--services");
        var services = output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (services.Length == 0)
        {
            throw new InvalidOperationException("Docker Compose did not report any configured services.");
        }

        return services;
    }

    private async Task<IReadOnlyList<ComposeContainerStatus>> GetComposeContainerStatusesAsync(string dockerComposePath)
    {
        var output = await RunDockerComposeForOutputAsync(
            dockerComposePath,
            TimeSpan.FromSeconds(30),
            imagePublicationSettings: null,
            "ps",
            "--all",
            "--format",
            "json");
        var containers = new List<ComposeContainerStatus>();
        var entries = ParseComposeStatusEntries(output);
        foreach (var status in entries)
        {
            try
            {
                var service = status["Service"]?.GetValue<string>();
                var state = status["State"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(service) || string.IsNullOrWhiteSpace(state))
                {
                    throw new JsonException("Docker Compose status is missing the service name or state.");
                }

                containers.Add(new ComposeContainerStatus(
                    service,
                    state,
                    status["Health"]?.GetValue<string>(),
                    status["ExitCode"]?.GetValue<int?>()));
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException(
                    $"Docker Compose returned an unreadable container status: {status.ToJsonString()}",
                    exception);
            }
        }

        return containers;
    }

    private static IReadOnlyList<JsonObject> ParseComposeStatusEntries(string output)
    {
        var trimmedOutput = output.Trim();
        if (string.IsNullOrWhiteSpace(trimmedOutput))
        {
            return [];
        }

        try
        {
            if (trimmedOutput.StartsWith("[", StringComparison.Ordinal))
            {
                return JsonNode.Parse(trimmedOutput)?.AsArray()
                    .Select(entry => entry?.AsObject() ?? throw new JsonException("Docker Compose returned an empty container status."))
                    .ToArray()
                    ?? [];
            }

            return trimmedOutput
                .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(line => JsonNode.Parse(line)?.AsObject() ?? throw new JsonException("Docker Compose returned an empty container status."))
                .ToArray();
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                "Docker Compose did not return JSON container status. Update Docker Compose to a version that supports 'docker compose ps --format json'.",
                exception);
        }
    }

    private static string FormatContainerStatus(ComposeContainerStatus container)
    {
        var health = string.IsNullOrWhiteSpace(container.Health) ? string.Empty : $", health={container.Health}";
        var exitCode = container.ExitCode is null ? string.Empty : $", exit={container.ExitCode}";
        return $"state={container.State}{health}{exitCode}";
    }

    /// <summary>
    /// Verifies that Docker Desktop has a public DNS resolver configured. Docker
    /// Desktop owns this setting, so the operator must apply it in Docker Desktop
    /// and restart Docker there before this process continues.
    /// </summary>
    private async Task<bool> EnsureGoogleDnsAsync()
    {
        const string dnsServer = "8.8.8.8";
        var configurationPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "Docker",
            "config",
            "daemon.json");

        try
        {
            var configuration = ReadDockerDaemonConfiguration(configurationPath);
            if (ConfigurationUsesDnsServer(configuration, dnsServer))
            {
                _console.WriteProgress($"Docker Engine is configured to use DNS server {dnsServer}.");
                return true;
            }

            _console.WriteWarning(
                $"Docker Engine is not configured to use DNS server {dnsServer}. " +
                "This can prevent Windows containers from resolving api.nuget.org.");

            _console.WriteProgress(
                "Open Docker Desktop > Settings > Docker Engine, add or update " +
                $"\"dns\": [\"{dnsServer}\"], preserve the other settings, click Apply & Restart, " +
                "and wait until the Docker engine is running.");
            if (!_console.ReadYesNo(
                    "Have you completed the Docker Desktop DNS configuration and restart (y/n)",
                    defaultValue: false))
            {
                _console.WriteProgress(
                    "Docker Compose build was skipped because the Docker Desktop DNS configuration was not confirmed.");
                return false;
            }

            try
            {
                var updatedConfiguration = ReadDockerDaemonConfiguration(configurationPath);
                if (!ConfigurationUsesDnsServer(updatedConfiguration, dnsServer))
                {
                    _console.WriteError(
                        $"Docker Desktop DNS configuration could not be verified: DNS server {dnsServer} is still missing from '{configurationPath}'.");
                    _console.WriteProgress("Docker Compose build was skipped. Apply the Docker Engine settings, then run ol again.");
                    return false;
                }

                await WaitForWindowsDockerEngineAsync(TimeSpan.FromMinutes(2));
                _console.WriteSuccess("Docker Desktop DNS configuration was confirmed and the Windows engine is ready for the build.");
                return true;
            }
            catch (InvalidOperationException exception)
            {
                _console.WriteError(
                    "Docker Desktop DNS configuration could not be verified after confirmation. " +
                    "Apply the settings manually, wait for the Windows engine, then run ol again.");
                _console.WriteProgress($"Docker DNS verification: {exception.Message}");
                return false;
            }
        }
        catch (JsonException exception)
        {
            _console.WriteError(
                $"Docker Engine configuration '{configurationPath}' is not valid JSON. " +
                "Correct it in Docker Desktop Settings > Docker Engine before retrying.");
            _console.WriteProgress($"Docker Engine configuration: {exception.Message}");
            return false;
        }
        catch (IOException exception)
        {
            _console.WriteError($"Docker Engine DNS configuration could not be read: {exception.Message}");
            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            _console.WriteError($"Docker Engine DNS configuration could not be read: {exception.Message}");
            return false;
        }
    }

    private async Task WaitForWindowsDockerEngineAsync(TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;
        var attempt = 0;
        string? lastFailure = null;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                var engineType = await GetDockerEngineTypeAsync(TimeSpan.FromSeconds(5));
                if (string.Equals(engineType, "windows", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (string.Equals(engineType, "linux", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "Docker Desktop restarted successfully but is using Linux containers. " +
                        "Switch Docker Desktop to Windows containers before retrying this deployment.");
                }

                lastFailure = $"Docker reported unsupported engine type '{engineType}'.";
            }
            catch (InvalidOperationException exception) when (
                !exception.Message.Contains("restarted successfully but is using Linux containers", StringComparison.Ordinal))
            {
                lastFailure = exception.Message;
            }

            attempt++;
            if (attempt % 5 == 0)
            {
                _console.WriteProgress($"Waiting for Docker Desktop ({attempt * 2} seconds): {lastFailure ?? "engine not ready"}");
            }

            await Task.Delay(TimeSpan.FromSeconds(2));
        }

        throw new InvalidOperationException(
            "Docker Desktop did not report the Windows container engine within the expected time after the restart. " +
            $"Last check: {lastFailure ?? "no response"}");
    }

    private static JsonObject ReadDockerDaemonConfiguration(string configurationPath)
    {
        if (!File.Exists(configurationPath) || string.IsNullOrWhiteSpace(File.ReadAllText(configurationPath)))
        {
            return [];
        }

        return JsonNode.Parse(File.ReadAllText(configurationPath))?.AsObject()
            ?? throw new JsonException("The root JSON value must be an object.");
    }

    private static bool ConfigurationUsesDnsServer(JsonObject configuration, string dnsServer) =>
        configuration["dns"] is JsonArray dnsServers &&
        dnsServers.Any(server =>
            server is JsonValue value &&
            value.TryGetValue<string>(out var configuredServer) &&
            string.Equals(configuredServer, dnsServer, StringComparison.Ordinal));

    private async Task<bool> EnsureWindowsContainersAsync()
    {
        var engineType = await GetDockerEngineTypeAsync();
        if (string.Equals(engineType, "windows", StringComparison.OrdinalIgnoreCase))
        {
            _console.WriteProgress("Docker is using Windows containers and is ready for the build.");
            return true;
        }

        if (!string.Equals(engineType, "linux", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Docker reported an unsupported container engine type '{engineType}'. Windows containers are required for this build.");
        }

        _console.WriteWarning("Docker is currently using Linux containers. This build requires Windows containers.");
        if (!_console.ReadYesNo("Switch Docker Desktop to Windows containers now (y/n)", defaultValue: false))
        {
            _console.WriteProgress("Docker Compose build was skipped because Windows containers were not enabled.");
            return false;
        }

        _console.WriteProgress("Switching Docker Desktop to Windows containers.");
        await RunDockerCommandAsync(["desktop", "engine", "use", "windows"], imagePublicationSettings: null);

        for (var attempt = 0; attempt < 30; attempt++)
        {
            await Task.Delay(TimeSpan.FromSeconds(2));
            try
            {
                engineType = await GetDockerEngineTypeAsync();
                if (string.Equals(engineType, "windows", StringComparison.OrdinalIgnoreCase))
                {
                    _console.WriteProgress("Docker switched to Windows containers and is ready for the build.");
                    return true;
                }
            }
            catch (InvalidOperationException) when (attempt < 29)
            {
                // Docker Desktop restarts its engine while switching container modes.
            }
        }

        throw new InvalidOperationException(
            "Docker Desktop did not report the Windows container engine within 60 seconds. Complete the switch in Docker Desktop, then retry the build.");
    }

    private async Task<string> GetDockerEngineTypeAsync(TimeSpan? commandTimeout = null)
    {
        var output = await RunDockerCommandAsync(
            ["info", "--format", "{{.OSType}}"],
            imagePublicationSettings: null,
            captureOutput: true,
            commandTimeout: commandTimeout ?? TimeSpan.FromSeconds(15));
        var engineType = output.Trim();
        if (string.IsNullOrWhiteSpace(engineType))
        {
            throw new InvalidOperationException("Docker did not report a container engine type.");
        }

        return engineType;
    }

    private async Task<string> RunDockerCommandAsync(
        IEnumerable<string> arguments,
        DockerImagePublicationSettings? imagePublicationSettings,
        bool captureOutput = false,
        TimeSpan? commandTimeout = null,
        string? standardInput = null)
    {
        var startInfo = new ProcessStartInfo("docker")
        {
            UseShellExecute = false,
            // Capture both streams so command output can be displayed live.
            RedirectStandardOutput = true,
            // Keep Docker's diagnostic output so a targeted recovery can
            // recognize Windows HNS network conflicts.
            RedirectStandardError = true,
            RedirectStandardInput = standardInput is not null,
        };
        if (imagePublicationSettings is not null)
        {
            startInfo.Environment["ORAKLLEARN_IMAGE_PREFIX"] = imagePublicationSettings.ImagePrefix;
            startInfo.Environment["ORAKLLEARN_IMAGE_TAG"] = imagePublicationSettings.ImageTag;
        }
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        try
        {
            using var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Unable to start the Docker command.");
            if (standardInput is not null)
            {
                await process.StandardInput.WriteLineAsync(standardInput);
                process.StandardInput.Close();
            }
            var standardOutputBuilder = new StringBuilder();
            var standardErrorBuilder = new StringBuilder();
            var standardOutput = ReadDockerStreamAsync(
                process.StandardOutput,
                standardOutputBuilder,
                display: !captureOutput,
                error: false);
            var standardError = ReadDockerStreamAsync(
                process.StandardError,
                standardErrorBuilder,
                display: !captureOutput,
                error: true);
            try
            {
                if (commandTimeout is { } timeout)
                {
                    using var timeoutCancellation = new CancellationTokenSource(timeout);
                    await process.WaitForExitAsync(timeoutCancellation.Token);
                }
                else
                {
                    await process.WaitForExitAsync();
                }
            }
            catch (OperationCanceledException) when (commandTimeout is not null)
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync();
                }

                throw new InvalidOperationException(
                    $"Docker command did not finish within {commandTimeout.Value.TotalSeconds:0} seconds.");
            }

            await standardOutput;
            await standardError;

            if (process.ExitCode != 0)
            {
                var error = standardErrorBuilder.ToString().Trim();
                throw new InvalidOperationException(
                    $"Docker command failed with exit code {process.ExitCode}. " +
                    (string.IsNullOrWhiteSpace(error) ? string.Empty : error));
            }

            return standardOutputBuilder.ToString();
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException(
                "Docker could not be started. Install Docker Desktop and make sure the 'docker' command is on PATH.",
                exception);
        }
    }

    private async Task ReadDockerStreamAsync(
        StreamReader reader,
        StringBuilder output,
        bool display,
        bool error)
    {
        var characters = new char[4096];
        var line = new StringBuilder();
        var carriageReturnPending = false;
        string? activeTransferKey = null;
        int characterCount;
        while ((characterCount = await reader.ReadAsync(characters.AsMemory())) > 0)
        {
            output.Append(characters, 0, characterCount);
            foreach (var character in characters.AsSpan(0, characterCount))
            {
                switch (character)
                {
                    case '\r':
                        if (display && line.Length > 0)
                        {
                            DisplayDockerLine(line.ToString(), error, replaceCurrentLine: true, ref activeTransferKey);
                        }

                        line.Clear();
                        carriageReturnPending = true;
                        break;
                    case '\n':
                        if (display)
                        {
                            if (carriageReturnPending)
                            {
                                _console.CompleteDockerProgressLine();
                                activeTransferKey = null;
                            }
                            else if (line.Length > 0)
                            {
                                DisplayDockerLine(line.ToString(), error, replaceCurrentLine: false, ref activeTransferKey);
                            }
                        }

                        line.Clear();
                        carriageReturnPending = false;
                        break;
                    default:
                        line.Append(character);
                        carriageReturnPending = false;
                        break;
                }
            }
        }

        if (display && line.Length > 0)
        {
            DisplayDockerLine(line.ToString(), error, replaceCurrentLine: carriageReturnPending, ref activeTransferKey);
        }

        if (display && carriageReturnPending)
        {
            _console.CompleteDockerProgressLine();
        }
    }

    private void DisplayDockerLine(string line, bool error, bool replaceCurrentLine, ref string? activeTransferKey)
    {
        if (replaceCurrentLine)
        {
            _console.WriteDockerOutput(line, error, replaceCurrentLine: true);
            return;
        }

        if (TryGetDockerTransferKey(line, out var transferKey))
        {
            if (activeTransferKey is not null && !string.Equals(activeTransferKey, transferKey, StringComparison.OrdinalIgnoreCase))
            {
                _console.CompleteDockerProgressLine();
            }

            _console.WriteDockerOutput(line, error, replaceCurrentLine: true);
            activeTransferKey = transferKey;
            return;
        }

        _console.CompleteDockerProgressLine();
        activeTransferKey = null;
        _console.WriteDockerOutput(line, error);
    }

    private static bool TryGetDockerTransferKey(string line, out string transferKey)
    {
        transferKey = string.Empty;
        var visibleLine = Regex.Replace(line, "\\x1B\\[[0-?]*[ -/]*[@-~]", string.Empty);
        var parts = visibleLine.Split([' ', '\t'], 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
        {
            return false;
        }

        var candidate = parts[0].TrimEnd(':');
        if (candidate.Length is < 6 or > 64 || !candidate.All(char.IsAsciiHexDigit))
        {
            return false;
        }

        transferKey = candidate;
        return true;
    }

    private static string FormatDockerComposeCommand(string dockerComposePath, IEnumerable<string> command) =>
        $"docker compose -f \"{dockerComposePath}\" {string.Join(' ', command)}";
}

internal sealed record DockerComposeDeploymentResult(
    bool BuildCompleted,
    bool DeploymentCompleted,
    int RemovedContainerCount,
    TimeSpan? BuildDuration,
    TimeSpan? DeploymentDuration)
{
    public static DockerComposeDeploymentResult NotRun { get; } = new(
        BuildCompleted: false,
        DeploymentCompleted: false,
        RemovedContainerCount: 0,
        BuildDuration: null,
        DeploymentDuration: null);
}

internal enum DockerImageAction
{
    Build,
    PullVersion,
}

internal sealed record DockerComposeDeploymentPlan(
    bool GenerateArtifacts,
    DockerImageAction ImageAction,
    bool PushImages,
    bool DeployServices,
    DockerImagePublicationSettings? ImageSettings)
{
    public bool BuildImages => ImageAction == DockerImageAction.Build;
    public bool PullImages => ImageAction == DockerImageAction.PullVersion;
}

internal sealed record ProvisioningPhaseDurations(
    TimeSpan? ConfigurationArtifactsGeneration,
    TimeSpan? DockerImageBuild,
    TimeSpan? DockerComposeDeployment)
{
    public TimeSpan Total =>
        (ConfigurationArtifactsGeneration ?? TimeSpan.Zero) +
        (DockerImageBuild ?? TimeSpan.Zero) +
        (DockerComposeDeployment ?? TimeSpan.Zero);
}

internal sealed record ComposeContainerStatus(
    string Service,
    string State,
    string? Health,
    int? ExitCode)
{
    public bool IsReady =>
        string.Equals(State, "running", StringComparison.OrdinalIgnoreCase) &&
        (string.IsNullOrWhiteSpace(Health) || string.Equals(Health, "healthy", StringComparison.OrdinalIgnoreCase));
}
