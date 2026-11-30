using System.Text;

namespace OraklLearnCli.Azure;

/// <summary>
/// Interactive console renderer aligned with ol: guidance is shown in
/// white, labels in yellow, typed values in green, and accepted text prompts
/// are replaced with a compact completed line when cursor control is available.
/// </summary>
internal sealed class ProvisioningConsole
{
    private const string LicenseNotice = "For personal use only. Commercial use requires a valid license from the author.";
    private const string SettingsDocumentationUrl = "https://github.com/jimmybourque/OraklLearnProject/wiki";
    private const string SettingsDocumentationLabel = "Settings documentation: " + SettingsDocumentationUrl;
    private const string LinkedInUrl = "https://ca.linkedin.com/in/jimmybourque/en";
    private const string LinkedInLine = "LinkedIn: " + LinkedInUrl;

    private (int Left, int Top)? _promptStart;
    private InteractionLogger? _logger;
    private readonly object _dockerOutputLock = new();
    private bool _dockerProgressActive;
    private int _dockerProgressWidth;
    private string? _dockerProgressLog;

    public bool SilentDefaults { get; set; }

    public void AttachLogger(InteractionLogger logger)
    {
        _logger = logger;
        Log($"Interaction log: {logger.Path}");
    }

    public void WriteHeader(string message)
    {
        WriteLine(message, ConsoleColor.Cyan);
        Log(message);
    }

    public void WriteProgress(string message)
    {
        WriteLine($"- {message}", ConsoleColor.Cyan);
        Log($"Progress: {message}");
    }

    public void WriteDockerOutput(string message, bool error = false, bool replaceCurrentLine = false)
    {
        lock (_dockerOutputLock)
        {
            var logMessage = $"Docker{(error ? " error" : "")}: {message}";
            if (replaceCurrentLine && !Console.IsOutputRedirected)
            {
                var output = $"  {message}";
                WithColor(ConsoleColor.White, () =>
                {
                    Console.Write('\r');
                    Console.Write(output);
                    if (_dockerProgressWidth > output.Length)
                    {
                        Console.Write(new string(' ', _dockerProgressWidth - output.Length));
                    }
                });
                _dockerProgressActive = true;
                _dockerProgressWidth = Math.Max(_dockerProgressWidth, output.Length);
                _dockerProgressLog = logMessage;
                return;
            }

            CompleteDockerProgressLineCore();
            WriteLine($"  {message}", ConsoleColor.White);
            Log(logMessage);
        }
    }

    public void CompleteDockerProgressLine()
    {
        lock (_dockerOutputLock)
        {
            CompleteDockerProgressLineCore();
        }
    }

    public void WriteSuccess(string message)
    {
        WriteLine(message, ConsoleColor.Green);
        Log($"Success: {message}");
    }

    public void WriteJbtiEvolutionLogo()
    {
        var logo = new[]
        {
            "JBTI EVOLUTION",
            "Created by Jimmy Bourque, Canada, Quebec",
            LinkedInLine,
            LicenseNotice,
        };
        Console.WriteLine();
        WriteCyanFrame(logo, centerContent: true, highlightPaths: false);
    }

    public void WriteStartupBanner(string version, string generatedConfigurationDirectory, string artifactInputsStatus)
    {
        var logo = new[]
        {
            $"JBTI EVOLUTION v{version}",
            "Created by Jimmy Bourque, Canada, Quebec",
            "LinkedIn: https://ca.linkedin.com/in/jimmybourque/en",
            LicenseNotice,
        };
        var references = GetArtifactReferenceLines()
            .Concat([
                string.Empty,
                $"Generated configuration directory: {generatedConfigurationDirectory}",
                artifactInputsStatus,
            ])
            .ToArray();
        var lines = logo.Concat([string.Empty]).Concat(references).ToArray();
        var contentWidth = lines.Max(line => line.Length) + 2;

        Console.WriteLine();
        WriteReferenceLine($"+{new string('-', contentWidth)}+");
        foreach (var line in logo)
        {
            if (string.Equals(line, LinkedInLine, StringComparison.Ordinal))
            {
                WriteLinkedInLinkLine(contentWidth);
            }
            else
            {
                WriteToolHeaderLine(line, contentWidth);
            }
        }

        WriteReferenceLine($"|{new string(' ', contentWidth)}|");
        foreach (var line in references)
        {
            if (line.StartsWith('\\') && line.Contains(" — ", StringComparison.Ordinal))
            {
                WriteReferencePathLine(line, contentWidth);
            }
            else if (string.Equals(line, SettingsDocumentationLabel, StringComparison.Ordinal))
            {
                WriteDocumentationLinkLine(contentWidth);
            }
            else
            {
                WriteReferenceLine($"| {line.PadRight(contentWidth - 2)} |");
            }
        }

        WriteReferenceLine($"+{new string('-', contentWidth)}+");
    }

    public void WriteError(string message)
    {
        WriteLine(message, ConsoleColor.Red);
        Log($"Error: {message}");
    }

    public void WriteWarning(string message)
    {
        WriteLine(message, ConsoleColor.Yellow);
        Log($"Warning: {message}");
    }

    public void WriteSilentPersistedValues(SavedUserInputs values)
    {
        var entries = new (string Label, string? Value, bool IsSecret)[]
        {
            ("Subscription ID", values.SubscriptionId, false),
            ("Azure resource group", values.ResourceGroupName, false),
            ("Azure region", values.Region, false),
            ("Azure Service Bus namespace", values.ServiceBusNamespaceName, false),
            ("Azure Storage account", values.StorageAccountName, false),
            ("Artifacts subdirectory", values.OutputSubdirectory, false),
            ("Docker image prefix", values.DockerImagePrefix, false),
            ("Docker image tag", values.DockerImageTag, false),
            ("Docker Hub organization access token", values.DockerHubOrganizationAccessToken, true),
            ("Initial administrator first name", values.AdminFirstName, false),
            ("Initial administrator last name", values.AdminLastName, false),
            ("Initial administrator user ID (email)", values.AdminUserId, false),
            ("Initial administrator credits", values.AdminCredits?.ToString(), false),
            ("Microsoft Entra app registration name prefix", values.EntraApplicationRegistrationPrefix, false),
            ("Public domain", values.PublicDomain, false),
            ("Endpoint > User Portal URL", values.PublicUrlUser, false),
            ("Endpoint > Admin Portal URL", values.PublicUrlAdmin, false),
            ("Azure AD > Tenant ID", values.AzureAdTenantId, false),
            ("User/Admin OpenID > Client ID", values.AzureAdClientIdUserAdmin, false),
            ("User/Admin OpenID > Audience", values.AzureAdAudienceUserAdmin, false),
            ("User/Admin OpenID > Scope", values.AzureAdScopeUserAdmin, false),
            ("User/Admin OpenID > Secret", values.AzureAdClientSecretUserAdmin, true),
            ("Catalog OpenID > Client ID", values.AzureAdClientIdCatalog, false),
            ("Catalog OpenID > Audience", values.AzureAdAudienceCatalog, false),
            ("Catalog OpenID > Scope", values.AzureAdScopeCatalog, false),
            ("Catalog user identity claim", values.AzureAdUserIdentityClaimCatalog, false),
            ("Catalog user display-name claim", values.AzureUserDisplayNameClaimCatalog, false),
            ("Allowed CORS origin > User site", values.CorsAllowedOriginUser, false),
            ("Allowed CORS origin > Admin site", values.CorsAllowedOriginAdmin, false),
            ("OpenAI API key", values.OpenAiApiKey, true),
        };
        var persistedEntries = entries.Where(entry => !string.IsNullOrWhiteSpace(entry.Value)).ToArray();
        if (persistedEntries.Length == 0)
        {
            WriteProgress("No persisted values were found in the artifacts directory.");
            return;
        }

        WriteSection("Silent-mode persisted values", "Values loaded from .artifacts-inputs.json.");
        foreach (var entry in persistedEntries)
        {
            var displayValue = entry.IsSecret ? "***" : entry.Value!;
            WriteLine($"  {entry.Label}: {displayValue}", ConsoleColor.White);
            Log($"Persisted value '{entry.Label}': {displayValue}");
        }
    }

    public void WriteArtifactReferenceFiles()
    {
        var lines = GetArtifactReferenceLines();
        Console.WriteLine();
        WriteCyanFrame(lines, centerContent: false, highlightPaths: true);
    }

    private static string[] GetArtifactReferenceLines() =>
    [
            "Artifact reference files",
            "\\olcli\\templates-containers-envs\\*.env — non-secret module settings",
            "\\olcli\\templates-containers-envs-secrets\\*_secrets.env — secret keys and order",
            "\\docker-compose.yml — generated Docker Compose deployment",
            "\\olcli\\appsettings.json — local OraklLearn CLI defaults",
            "\\.generated-config\\<name>\\.artifacts-inputs.json — saved artifact values",
            string.Empty,
            "Use these files to customize non-sensitive settings, such as the model assigned to a specific processor.",
            "OraklLearn CLI manages only the critical and sensitive values required to provision Docker infrastructure",
            "and generate OraklLearn application configuration.",
            string.Empty,
            SettingsDocumentationLabel,
    ];

    public string ReadRequired(
        string label,
        string? defaultValue = null,
        string? comment = null,
        bool acceptSilentDefault = true)
    {
        var hasDefaultValue = !string.IsNullOrWhiteSpace(defaultValue);

        if (SilentDefaults && acceptSilentDefault && hasDefaultValue)
        {
            Log($"Prompt '{label}': [silent default used] {defaultValue}");
            return defaultValue!;
        }

        WriteComment(comment);

        while (true)
        {
            var suffix = hasDefaultValue ? $" [default: {defaultValue}, if ENTER]" : string.Empty;
            BeginPrompt();
            Write("  ", ConsoleColor.Gray);
            Write(label, ConsoleColor.Yellow);
            Write($"{suffix}: ", ConsoleColor.Gray);
            var response = ReadLine(ConsoleColor.Green);
            if (response is null)
            {
                EndPrompt();
                throw new InvalidOperationException($"Input ended before the required value '{label}' was confirmed.");
            }

            var value = response.Trim();

            if (!string.IsNullOrWhiteSpace(value))
            {
                CompletePrompt(label, value);
                Log($"Prompt '{label}': {value}");
                return value;
            }

            if (hasDefaultValue)
            {
                CompletePrompt(label, defaultValue!);
                Log($"Prompt '{label}': [default used] {defaultValue}");
                return defaultValue!;
            }

            EndPrompt();
            WriteLine("A non-empty value is required.", ConsoleColor.Yellow);
        }
    }

    public bool ReadYesNo(string label, bool defaultValue = false, string? comment = null)
    {
        WriteComment(comment);
        while (true)
        {
            var defaultLabel = defaultValue ? "y" : "n";
            BeginPrompt();
            Write("  ", ConsoleColor.Gray);
            Write(label, ConsoleColor.Yellow);
            Write($" [default: {defaultLabel}]: ", ConsoleColor.Gray);
            var value = ReadLine(ConsoleColor.Green)?.Trim();

            if (string.IsNullOrEmpty(value))
            {
                CompletePrompt(label, defaultLabel);
                Log($"Prompt '{label}': [default used] {defaultValue}");
                return defaultValue;
            }

            if (value.Equals("y", StringComparison.OrdinalIgnoreCase))
            {
                CompletePrompt(label, value);
                Log($"Prompt '{label}': true");
                return true;
            }

            if (value.Equals("n", StringComparison.OrdinalIgnoreCase))
            {
                CompletePrompt(label, value);
                Log($"Prompt '{label}': false");
                return false;
            }

            EndPrompt();
            WriteLine("Enter only y or n.", ConsoleColor.Yellow);
        }
    }

    public int ReadNonNegativeInteger(string label, int defaultValue, string? comment = null)
    {
        if (SilentDefaults)
        {
            Log($"Prompt '{label}': [silent default used] {defaultValue}");
            return defaultValue;
        }

        WriteComment(comment);
        while (true)
        {
            BeginPrompt();
            Write("  ", ConsoleColor.Gray);
            Write(label, ConsoleColor.Yellow);
            Write($" [default: {defaultValue}, if ENTER]: ", ConsoleColor.Gray);
            var value = ReadLine(ConsoleColor.Green)?.Trim();

            if (string.IsNullOrEmpty(value))
            {
                CompletePrompt(label, defaultValue.ToString());
                Log($"Prompt '{label}': [default used] {defaultValue}");
                return defaultValue;
            }

            if (int.TryParse(value, out var parsed) && parsed >= 0)
            {
                CompletePrompt(label, parsed.ToString());
                Log($"Prompt '{label}': {parsed}");
                return parsed;
            }

            EndPrompt();
            WriteLine("Enter a non-negative whole number.", ConsoleColor.Yellow);
        }
    }

    public AzureSubscription ReadSubscription(
        IReadOnlyList<AzureSubscription> subscriptions,
        string? defaultSubscriptionId = null)
    {
        var savedSubscription = subscriptions.FirstOrDefault(
            subscription => string.Equals(subscription.Id, defaultSubscriptionId, StringComparison.OrdinalIgnoreCase));
        if (SilentDefaults && savedSubscription is not null)
        {
            Log($"Prompt 'Subscription number': [silent default used] {savedSubscription.Name} ({savedSubscription.Id})");
            return savedSubscription;
        }

        WriteSection("Azure subscriptions", "Choose the enabled subscription where OraklLearn resources will be deployed.");
        for (var index = 0; index < subscriptions.Count; index++)
        {
            var subscription = subscriptions[index];
            WriteLine($"  [{index + 1}] {subscription.Name}", ConsoleColor.White);
            WriteLine($"      Subscription ID: {subscription.Id}", ConsoleColor.White);
            if (!string.IsNullOrWhiteSpace(subscription.TenantId))
            {
                WriteLine($"      Tenant ID: {subscription.TenantId}", ConsoleColor.White);
            }
        }

        while (true)
        {
            const string label = "Subscription number";
            var defaultIndex = Array.FindIndex(
                subscriptions.ToArray(),
                subscription => string.Equals(subscription.Id, defaultSubscriptionId, StringComparison.OrdinalIgnoreCase));
            var suffix = defaultIndex >= 0 ? $" [default: {defaultIndex + 1}, if ENTER]" : string.Empty;
            BeginPrompt();
            Write("  ", ConsoleColor.Gray);
            Write(label, ConsoleColor.Yellow);
            Write($" [1-{subscriptions.Count}]{suffix}: ", ConsoleColor.Gray);
            var response = ReadLine(ConsoleColor.Green)?.Trim();
            if (string.IsNullOrEmpty(response) && defaultIndex >= 0)
            {
                var subscription = subscriptions[defaultIndex];
                CompletePrompt(label, $"{subscription.Name} ({subscription.Id})");
                return subscription;
            }

            if (int.TryParse(response, out var selection) &&
                selection >= 1 &&
                selection <= subscriptions.Count)
            {
                var subscription = subscriptions[selection - 1];
                CompletePrompt(label, $"{subscription.Name} ({subscription.Id})");
                Log($"Prompt '{label}': {subscription.Name} ({subscription.Id})");
                return subscription;
            }

            EndPrompt();
            WriteLine($"Enter a number from 1 to {subscriptions.Count}.", ConsoleColor.Yellow);
        }
    }

    public string ReadSecret(string label, string? defaultValue = null, string? comment = null)
    {
        if (SilentDefaults && defaultValue is not null)
        {
            Log($"Prompt '{label}': [silent saved value used]");
            return defaultValue;
        }

        WriteComment(comment);

        while (true)
        {
            BeginPrompt();
            Write("  ", ConsoleColor.Gray);
            Write(label, ConsoleColor.Yellow);
            var suffix = defaultValue is null
                ? " (hidden): "
                : " (hidden) [default: ***, if ENTER]: ";
            Write(suffix, ConsoleColor.Gray);
            var response = ReadSecretValue(ConsoleColor.Green);
            if (response is null)
            {
                EndPrompt();
                throw new InvalidOperationException($"Input ended before the required secret '{label}' was confirmed.");
            }

            var value = response.Trim();
            if (!string.IsNullOrWhiteSpace(value))
            {
                _promptStart = null;
                Log($"Prompt '{label}': [secret entered]");
                return value;
            }

            if (defaultValue is not null)
            {
                CompletePrompt(label, "***");
                Log($"Prompt '{label}': [saved value used]");
                return defaultValue;
            }

            EndPrompt();
            WriteLine("A non-empty value is required.", ConsoleColor.Yellow);
        }
    }

    public void WriteSection(string title, string description)
    {
        Console.WriteLine();
        WriteLine($"[{title}] {description}", ConsoleColor.Cyan);
        Log($"Section [{title}] {description}");
    }

    public void WriteDeploymentSummary(
        ProvisioningRequest request,
        AzureProvisionedValues azure,
        string outputDirectory,
        InitialAdminAccountProvisioningResult initialAdminAccount,
        EntraApplicationValues entraApplications)
    {
        Console.WriteLine();
        Log("Deployment summary");
        void SummaryLine(string line, ConsoleColor color = ConsoleColor.White)
        {
            WriteLine(line, color);
            Log(line);
        }

        SummaryLine("Deployment summary", ConsoleColor.Green);
        SummaryLine("Provisioned resources (created or reused):", ConsoleColor.Cyan);
        SummaryLine($"+-- Subscription: {request.SubscriptionId}");
        SummaryLine($"+-- Resource group: {request.ResourceGroupName} ({request.Region})");
        SummaryLine($"    +-- Storage account: {request.StorageAccountName}");
        SummaryLine("    |   +-- Blob containers");
        foreach (var container in new[]
        {
            "profile",
            "catalog",
            "transaction-tracing",
            "exam-revision-project",
            "exam-editor-caching",
            "book-editor-caching",
            "transaction-working",
            "indexer",
            "mutex",
        })
        {
            SummaryLine($"    |       +-- {container}");
        }

        switch (initialAdminAccount.Status)
        {
            case InitialAdminAccountProvisioningStatus.Added:
                SummaryLine($"    +-- Initial administrator account: added ({initialAdminAccount.Account?.UserId})", ConsoleColor.Green);
                break;
            case InitialAdminAccountProvisioningStatus.IgnoredExistingAccount:
                SummaryLine("    +-- Initial administrator account: ignored (an account already exists)", ConsoleColor.Yellow);
                break;
            case InitialAdminAccountProvisioningStatus.IgnoredConcurrentCreation:
                SummaryLine("    +-- Initial administrator account: ignored (created concurrently)", ConsoleColor.Yellow);
                break;
            default:
                throw new InvalidOperationException($"Unknown initial administrator account status '{initialAdminAccount.Status}'.");
        }

        var entraAction = entraApplications.WasInitialized ? "initialized" : "reused";
        SummaryLine($"    +-- Microsoft Entra app registrations: {entraAction}", ConsoleColor.Cyan);
        SummaryLine($"    |   +-- {entraApplications.FrontendDisplayName}");
        SummaryLine($"    |   |   +-- Client ID: {entraApplications.FrontendClientId}");
        SummaryLine($"    |   |   +-- Application ID URI: api://{entraApplications.FrontendClientId}");
        SummaryLine("    |   |   +-- App roles: user.all, admin.all");
        SummaryLine($"    |   +-- {entraApplications.CatalogDisplayName}");
        SummaryLine($"    |   |   +-- Client ID: {entraApplications.CatalogClientId}");
        SummaryLine($"    |   |   +-- Application ID URI: api://{entraApplications.CatalogClientId}");
        SummaryLine($"    |   +-- OBO delegated scope: {entraApplications.FrontendDisplayName} -> {entraApplications.CatalogDisplayName} ({EntraApplicationProvisionerScope.UserAccess})");

        SummaryLine($"    +-- Service Bus namespace: {request.ServiceBusNamespaceName}");
        SummaryLine("    |   +-- Queues");
        foreach (var queue in new[] { "slow", "moderated", "fast", "indexing" })
        {
            SummaryLine($"    |       +-- {queue}");
        }

        SummaryLine("    |   +-- Queue policies");
        SummaryLine("    |       +-- orakllearn-admin-send: indexing / Send");
        SummaryLine("    |       +-- orakllearn-user-send: slow, moderated, fast, indexing / Send");
        SummaryLine("    |       +-- orakllearn-generator-listen: slow, moderated, fast / Listen");
        SummaryLine("    |       +-- orakllearn-indexer-listen: indexing / Listen");
        SummaryLine($"    +-- Log Analytics workspace: {request.ServiceBusNamespaceName}-logs");
        SummaryLine($"    +-- Application Insights: {request.ServiceBusNamespaceName}-insights");
        SummaryLine("    +-- Required resource providers: Registered");

        SummaryLine("Generated configuration files:", ConsoleColor.Cyan);
        foreach (var module in new[] { "admin", "user", "generator", "indexer", "catalog" })
        {
            SummaryLine($"+-- {Path.Combine(outputDirectory, module, $"{module}.env")}");
            SummaryLine($"+-- {Path.Combine(outputDirectory, module, $"{module}_secrets.env")}");
            SummaryLine($"+-- {Path.Combine(outputDirectory, module, "appsettings.secrets.json")}");
        }
        SummaryLine("Docker Compose deployment file:", ConsoleColor.Cyan);
        var dockerComposePath = Path.Combine(outputDirectory, "docker-compose.yml");
        SummaryLine($"+-- {dockerComposePath}");
        SummaryLine("Docker Compose commands:", ConsoleColor.Cyan);
        SummaryLine($"Build: docker compose -f \"{dockerComposePath}\" build", ConsoleColor.Green);
        SummaryLine($"Deploy: docker compose -f \"{dockerComposePath}\" up --detach", ConsoleColor.Green);
        SummaryLine("Build and deploy:", ConsoleColor.Cyan);
        SummaryLine($"docker compose -f \"{dockerComposePath}\" up --build --detach", ConsoleColor.Green);

        SummaryLine($"Service Bus credentials generated: {azure.ServiceBusConnectionStrings.Count}");
        Log($"Wrap-up: subscription={request.SubscriptionId}; resourceGroup={request.ResourceGroupName}; " +
            $"region={request.Region}; storage={request.StorageAccountName}; " +
            $"serviceBus={request.ServiceBusNamespaceName}; output={outputDirectory}; " +
            $"compose={dockerComposePath}; " +
            $"serviceBusCredentials={azure.ServiceBusConnectionStrings.Count}");
    }

    public void WriteDockerComposeDeploymentResult(DockerComposeDeploymentResult result)
    {
        WriteSection("Docker Compose deployment result", "Final Docker deployment status.");
        if (result.DeploymentCompleted)
        {
            WriteSuccess("Docker Compose deployment completed.");
            WriteProgress($"Existing containers found before deployment: {result.RemovedContainerCount}");
            if (!result.BuildCompleted)
            {
                WriteProgress("Docker Compose images were not built during this run.");
            }
            return;
        }

        if (!result.DeploymentCompleted)
        {
            WriteProgress(result.BuildCompleted
                ? "Docker Compose build completed; deployment was skipped."
                : "Docker Compose build and deployment were skipped.");
            return;
        }
    }

    public void WritePhaseTimingSummary(ProvisioningPhaseDurations durations)
    {
        WriteSection("Phase timing summary", "Measured execution time for the configuration, image build, and Docker Compose deployment phases.");
        WriteProgress($"Configuration files generated: {FormatPhaseDuration(durations.ConfigurationArtifactsGeneration)}");
        WriteProgress($"Docker image build: {FormatPhaseDuration(durations.DockerImageBuild)}");
        WriteProgress($"Docker Compose deployment: {FormatPhaseDuration(durations.DockerComposeDeployment)}");
        WriteSuccess($"Total for the three phases: {FormatDuration(durations.Total)}");
    }

    private static string FormatPhaseDuration(TimeSpan? duration) =>
        duration is { } measuredDuration ? FormatDuration(measuredDuration) : "not run";

    private static string FormatDuration(TimeSpan duration) =>
        $"{(int)duration.TotalHours:00}:{duration.Minutes:00}:{duration.Seconds:00}.{duration.Milliseconds:000}";

    private void BeginPrompt()
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
        {
            return;
        }

        _promptStart = (Console.CursorLeft, Console.CursorTop);
    }

    private void CompletePrompt(string key, string value)
    {
        if (_promptStart is not { } promptStart || Console.IsInputRedirected || Console.IsOutputRedirected)
        {
            return;
        }

        try
        {
            var lastPromptRow = Console.CursorTop;
            var blankLine = new string(' ', Math.Max(Console.BufferWidth - 1, 1));
            for (var row = promptStart.Top; row <= lastPromptRow; row++)
            {
                Console.SetCursorPosition(0, row);
                Console.Write(blankLine);
            }

            Console.SetCursorPosition(promptStart.Left, promptStart.Top);
            Write("  ", ConsoleColor.Gray);
            Write(key, ConsoleColor.Yellow);
            Write(": ", ConsoleColor.Gray);
            Write(value, ConsoleColor.Green);
            Console.WriteLine();
        }
        catch (ArgumentOutOfRangeException)
        {
            // Keep the accepted input visible when terminal dimensions change.
        }
        catch (IOException)
        {
            // Keep the accepted input visible when cursor control is unavailable.
        }
        finally
        {
            _promptStart = null;
        }
    }

    private void EndPrompt()
    {
        if (!Console.IsInputRedirected && !Console.IsOutputRedirected)
        {
            Console.WriteLine();
        }

        _promptStart = null;
    }

    private static void Write(string value, ConsoleColor? color = null)
    {
        WithColor(color, () => Console.Write(value));
    }

    private static void WriteLine(string value, ConsoleColor? color = null)
    {
        WithColor(color, () => Console.WriteLine(value));
    }

    private static string? ReadLine(ConsoleColor? color)
    {
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
        {
            return Console.ReadLine();
        }

        var value = new StringBuilder();
        var originalColor = SetColor(color);
        try
        {
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter)
                {
                    return value.ToString();
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (value.Length > 0)
                    {
                        value.Length--;
                        Console.Write("\b \b");
                    }

                    continue;
                }

                if (!char.IsControl(key.KeyChar))
                {
                    value.Append(key.KeyChar);
                    Console.Write(key.KeyChar);
                }
            }
        }
        finally
        {
            RestoreColor(originalColor);
        }
    }

    private static string? ReadSecretValue(ConsoleColor? color)
    {
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine();
        }

        var value = new StringBuilder();
        var originalColor = SetColor(color);
        try
        {
            while (true)
            {
                var key = Console.ReadKey(intercept: true);
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return value.ToString();
                }

                if (key.Key == ConsoleKey.Backspace)
                {
                    if (value.Length > 0)
                    {
                        value.Length--;
                        Console.Write("\b \b");
                    }

                    continue;
                }

                if (!char.IsControl(key.KeyChar))
                {
                    value.Append(key.KeyChar);
                    Console.Write('*');
                }
            }
        }
        finally
        {
            RestoreColor(originalColor);
        }
    }

    private void WriteComment(string? comment)
    {
        if (string.IsNullOrWhiteSpace(comment))
        {
            return;
        }

        var isFirstLine = true;
        foreach (var line in comment.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                WriteLine($"{(isFirstLine ? "> " : "  ")}{line}", ConsoleColor.White);
                Log($"Comment: {line}");
                isFirstLine = false;
            }
        }
    }

    private void Log(string message) => _logger?.Write(message);

    private void WriteCyanFrame(IReadOnlyList<string> lines, bool centerContent, bool highlightPaths)
    {
        var contentWidth = lines.Max(line => line.Length) + 2;
        WriteReferenceLine($"+{new string('-', contentWidth)}+");
        foreach (var line in lines)
        {
            if (highlightPaths && line.StartsWith('\\') && line.Contains(" — ", StringComparison.Ordinal))
            {
                WriteReferencePathLine(line, contentWidth);
                continue;
            }

            var framedLine = centerContent
                ? $"|{new string(' ', (contentWidth - line.Length) / 2)}{line}{new string(' ', contentWidth - ((contentWidth - line.Length) / 2) - line.Length)}|"
                : $"| {line.PadRight(contentWidth - 2)} |";
            WriteReferenceLine(framedLine);
        }

        WriteReferenceLine($"+{new string('-', contentWidth)}+");
    }

    private void WriteReferencePathLine(string line, int contentWidth)
    {
        var separatorIndex = line.IndexOf(" — ", StringComparison.Ordinal);
        var path = line[..separatorIndex];
        var explanation = line[separatorIndex..];
        var framedLine = $"| {line.PadRight(contentWidth - 2)} |";
        Write("| ", ConsoleColor.Cyan);
        Write(path, ConsoleColor.White);
        Write(explanation, ConsoleColor.Gray);
        Write(new string(' ', contentWidth - 2 - line.Length), ConsoleColor.Gray);
        WriteLine(" |", ConsoleColor.Cyan);
        Log(framedLine);
    }

    private void WriteCenteredReferenceLine(string line, int contentWidth)
    {
        var leftPadding = (contentWidth - line.Length) / 2;
        var rightPadding = contentWidth - leftPadding - line.Length;
        WriteReferenceLine($"|{new string(' ', leftPadding)}{line}{new string(' ', rightPadding)}|");
    }

    private void WriteDocumentationLinkLine(int contentWidth)
    {
        var prefix = "Settings documentation: ";
        var linkLabel = SettingsDocumentationUrl;
        var framedLine = $"| {SettingsDocumentationLabel.PadRight(contentWidth - 2)} |";
        if (Console.IsOutputRedirected)
        {
            WriteReferenceLine($"| {($"{prefix}{SettingsDocumentationUrl}").PadRight(contentWidth - 2)} |");
            return;
        }

        Write("| ", ConsoleColor.Cyan);
        Write(prefix, ConsoleColor.Gray);
        WithColor(ConsoleColor.White, () =>
        {
            Console.Write($"\u001b]8;;{SettingsDocumentationUrl}\u001b\\{linkLabel}\u001b]8;;\u001b\\");
        });
        Write(new string(' ', contentWidth - 2 - SettingsDocumentationLabel.Length), ConsoleColor.Gray);
        WriteLine(" |", ConsoleColor.Cyan);
        Log(framedLine);
    }

    private void WriteLinkedInLinkLine(int contentWidth)
    {
        const string prefix = "LinkedIn: ";
        var leftPadding = (contentWidth - LinkedInLine.Length) / 2;
        var rightPadding = contentWidth - leftPadding - LinkedInLine.Length;
        var framedLine = $"|{new string(' ', leftPadding)}{LinkedInLine}{new string(' ', rightPadding)}|";
        if (Console.IsOutputRedirected)
        {
            WriteReferenceLine(framedLine);
            return;
        }

        Write($"|{new string(' ', leftPadding)}", ConsoleColor.Cyan);
        Write(prefix, ConsoleColor.Cyan);
        WithColor(ConsoleColor.White, () =>
        {
            Console.Write($"\u001b]8;;{LinkedInUrl}\u001b\\{LinkedInUrl}\u001b]8;;\u001b\\");
        });
        Write(new string(' ', rightPadding), ConsoleColor.Cyan);
        WriteLine("|", ConsoleColor.Cyan);
        Log(framedLine);
    }

    private void WriteToolHeaderLine(string line, int contentWidth)
    {
        var leftPadding = (contentWidth - line.Length) / 2;
        var rightPadding = contentWidth - leftPadding - line.Length;
        WriteReferenceLine($"|{new string(' ', leftPadding)}{line}{new string(' ', rightPadding)}|");
    }

    private void WriteReferenceLine(string value)
    {
        WriteLine(value, ConsoleColor.Cyan);
        Log(value);
    }

    private void CompleteDockerProgressLineCore()
    {
        if (!_dockerProgressActive)
        {
            return;
        }

        Console.WriteLine();
        if (_dockerProgressLog is not null)
        {
            Log(_dockerProgressLog);
        }

        _dockerProgressActive = false;
        _dockerProgressWidth = 0;
        _dockerProgressLog = null;
    }

    private static void WithColor(ConsoleColor? color, Action action)
    {
        var originalColor = SetColor(color);
        try
        {
            action();
        }
        finally
        {
            RestoreColor(originalColor);
        }
    }


    private static ConsoleColor? SetColor(ConsoleColor? color)
    {
        if (!color.HasValue || Console.IsOutputRedirected)
        {
            return null;
        }

        var originalColor = Console.ForegroundColor;
        Console.ForegroundColor = color.Value;
        return originalColor;
    }

    private static void RestoreColor(ConsoleColor? originalColor)
    {
        if (originalColor.HasValue && !Console.IsOutputRedirected)
        {
            Console.ForegroundColor = originalColor.Value;
        }
    }
}
