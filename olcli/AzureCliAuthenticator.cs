using System.Diagnostics;
using System.Text.Json;
using Azure.Core;
using Azure.Identity;

namespace OraklLearnCli.Azure;

/// <summary>
/// Ensures an Azure CLI sign-in exists, then exposes its token through the Azure
/// SDK. Azure CLI is intentionally used only for the interactive sign-in;
/// Azure resources are provisioned through the .NET management SDK and
/// Microsoft Entra registrations through Microsoft Graph.
/// </summary>
internal static class AzureCliAuthenticator
{
    private static readonly string[] RequiredResourceProviders =
    [
        "Microsoft.Resources",
        "Microsoft.Storage",
        "Microsoft.ServiceBus",
        "Microsoft.OperationalInsights",
        "Microsoft.Insights",
    ];
    private static readonly string AzureCliPath = ResolveAzureCliPath();

    public static void ConfirmSubscriptionOwnerRole(ProvisioningConsole console)
    {
        console.WriteSection(
            "Azure subscription permissions",
            "The selected Azure account must have the required subscription-level access before sign-in.");
        console.WriteWarning(
            "Required Azure role: Owner on the target subscription. This is required to provision OraklLearn resources and register resource providers.");

        if (!console.ReadYesNo("Do you have the Owner role on the target Azure subscription (y/n)"))
        {
            throw new InvalidOperationException(
                "The Azure Owner role is required on the target subscription before OraklLearn provisioning can continue.");
        }
    }

    public static async Task AuthenticateAsync(ProvisioningConsole console)
    {
        EnsureAzureCliDirectoryIsOnPath();
        console.WriteProgress("Checking the Azure CLI session.");

        if (await RunAzureCliAsync("account show --output none") != 0)
        {
            console.WriteProgress("Starting 'az login'. Complete the sign-in in your browser, then return here.");
            var exitCode = await RunAzureCliAsync("login --output none");
            if (exitCode != 0)
            {
                throw new InvalidOperationException($"'az login' failed with exit code {exitCode}.");
            }
        }

        console.WriteSuccess("Azure CLI authentication is ready.");
    }

    public static async Task<TokenCredential> GetCredentialAsync(
        AzureSubscription subscription,
        ProvisioningConsole console)
    {
        EnsureAzureCliDirectoryIsOnPath();
        console.WriteProgress($"Selecting Azure subscription '{subscription.Name}'.");

        var exitCode = await RunAzureCliAsync($"account set --subscription \"{subscription.Id}\"");
        if (exitCode != 0)
        {
            throw new InvalidOperationException($"Unable to select Azure subscription '{subscription.Name}'.");
        }

        var options = string.IsNullOrWhiteSpace(subscription.TenantId)
            ? new AzureCliCredentialOptions()
            : new AzureCliCredentialOptions { TenantId = subscription.TenantId };
        var credential = new AzureCliCredential(options);
        return new ClaimsChallengeCredential(
            credential,
            subscription.TenantId,
            () => console.WriteWarning(
                "Azure requires additional multi-factor authentication. Complete the Microsoft Entra browser sign-in to satisfy the required claims."));
    }

    public static async Task EnsureResourceProvidersRegisteredAsync(ProvisioningConsole console)
    {
        console.WriteProgress("Checking the required Azure resource providers.");

        foreach (var provider in RequiredResourceProviders)
        {
            var result = await RunAzureCliWithOutputAsync(
                $"provider show --namespace {provider} --query registrationState --output tsv");
            if (result.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"Unable to check Azure resource provider '{provider}': {result.Error.Trim()}");
            }

            if (string.Equals(result.Output.Trim(), "Registered", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            console.WriteProgress($"Registering Azure resource provider '{provider}'.");
            var exitCode = await RunAzureCliAsync($"provider register --namespace {provider} --wait");
            if (exitCode != 0)
            {
                throw new InvalidOperationException(
                    $"Unable to register Azure resource provider '{provider}'. " +
                    "The signed-in account needs permission to register providers in this subscription.");
            }
        }
    }

    public static async Task<IReadOnlyList<AzureSubscription>> GetEnabledSubscriptionsAsync()
    {
        var result = await RunAzureCliWithOutputAsync("account list --all --output json");
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"Unable to list Azure subscriptions: {result.Error.Trim()}");
        }

        try
        {
            using var document = JsonDocument.Parse(result.Output);
            var subscriptions = document.RootElement
                .EnumerateArray()
                .Where(subscription =>
                    subscription.TryGetProperty("state", out var state) &&
                    string.Equals(state.GetString(), "Enabled", StringComparison.OrdinalIgnoreCase))
                .Select(subscription => new AzureSubscription(
                    subscription.GetProperty("id").GetString()
                        ?? throw new InvalidOperationException("Azure CLI returned a subscription without an ID."),
                    subscription.GetProperty("name").GetString()
                        ?? throw new InvalidOperationException("Azure CLI returned a subscription without a name."),
                    subscription.TryGetProperty("tenantId", out var tenantId) ? tenantId.GetString() : null))
                .OrderBy(subscription => subscription.Name, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (subscriptions.Length == 0)
            {
                throw new InvalidOperationException("No enabled Azure subscriptions are available for the signed-in account.");
            }

            return subscriptions;
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("Azure CLI returned an invalid subscription list.", exception);
        }
    }

    private static async Task<int> RunAzureCliAsync(string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = AzureCliPath,
            Arguments = arguments,
            UseShellExecute = false,
        }) ?? throw new InvalidOperationException(
            "Azure CLI ('az') was not found. Install Azure CLI and make sure the 'az' command is in the PATH.");

        await process.WaitForExitAsync();
        return process.ExitCode;
    }

    public static async Task<string> GetActiveTenantIdAsync()
    {
        var result = await RunAzureCliWithOutputAsync("account show --output json");
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"Unable to read the active Azure account: {result.Error.Trim()}");
        }

        try
        {
            using var document = JsonDocument.Parse(result.Output);
            return document.RootElement.GetProperty("tenantId").GetString()
                ?? throw new InvalidOperationException("The active Azure account has no tenant ID.");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("Azure CLI returned invalid active-account data.", exception);
        }
    }

    private static async Task<AzureCliResult> RunAzureCliWithOutputAsync(string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = AzureCliPath,
            Arguments = arguments,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        }) ?? throw new InvalidOperationException(
            "Azure CLI ('az') was not found. Install Azure CLI and make sure the 'az' command is in the PATH.");

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return new AzureCliResult(process.ExitCode, await outputTask, await errorTask);
    }

    private sealed record AzureCliResult(int ExitCode, string Output, string Error);

    private static string ResolveAzureCliPath()
    {
        if (!OperatingSystem.IsWindows())
        {
            return "az";
        }

        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var candidates = new[]
        {
            Path.Combine(programFiles, "Microsoft SDKs", "Azure", "CLI2", "wbin", "az.cmd"),
            Path.Combine(programFilesX86, "Microsoft SDKs", "Azure", "CLI2", "wbin", "az.cmd"),
        };

        return candidates.FirstOrDefault(File.Exists) ?? "az";
    }

    private static void EnsureAzureCliDirectoryIsOnPath()
    {
        var directory = Path.GetDirectoryName(AzureCliPath);
        if (string.IsNullOrWhiteSpace(directory) || !Path.IsPathFullyQualified(AzureCliPath))
        {
            return;
        }

        var path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        if (path.Split(Path.PathSeparator).Any(entry =>
                string.Equals(entry.TrimEnd(Path.DirectorySeparatorChar), directory, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        Environment.SetEnvironmentVariable("PATH", string.IsNullOrEmpty(path)
            ? directory
            : $"{directory}{Path.PathSeparator}{path}");
    }

}

internal sealed record AzureSubscription(string Id, string Name, string? TenantId);
