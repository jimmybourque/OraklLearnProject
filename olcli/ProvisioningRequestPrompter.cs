namespace OraklLearnCli.Azure;

internal static class ArtifactDirectory
{
    public const string RootDirectoryName = ".generated-config";

    public static string GetPath(string workingDirectory, string outputSubdirectory) =>
        Path.Combine(workingDirectory, RootDirectoryName, outputSubdirectory);
}

internal static class ProvisioningRequestPrompter
{
    public static string CollectOutputSubdirectory(
        ProvisioningConsole console,
        string? defaultValue,
        string? explicitValue = null)
    {
        console.WriteSection("Configuration artifacts", "Secret environment and appsettings JSON files will be generated.");
        if (explicitValue is not null)
        {
            ValidateLeafDirectoryName(explicitValue);
            return explicitValue;
        }

        var outputSubdirectory = console.ReadRequired(
            "Configuration artifacts subdirectory",
            defaultValue,
            $"It will be created or updated under '{Path.Combine(Directory.GetCurrentDirectory(), ArtifactDirectory.RootDirectoryName)}'.");
        ValidateLeafDirectoryName(outputSubdirectory);
        return outputSubdirectory;
    }

    public static ProvisioningRequest Collect(
        ProvisioningConsole console,
        AzureSubscription subscription,
        SavedUserInputs savedInputs,
        string outputSubdirectory)
    {
        console.WriteSection("Azure resource settings", "These values identify the Azure resources to create or reuse.");

        var resourceGroupName = console.ReadRequired(
            "Azure resource group",
            savedInputs.ResourceGroupName,
            comment: "The resource group is created in the selected region when it does not exist.");
        var region = console.ReadRequired(
            "Azure region",
            savedInputs.Region,
            comment: "Example: canadacentral. The region must support Storage, Service Bus, and Application Insights.");
        var serviceBusNamespaceName = console.ReadRequired(
            "Azure Service Bus namespace name",
            savedInputs.ServiceBusNamespaceName,
            comment: "Use a globally unique name. The tool creates the namespace at the Standard tier when missing.");
        var storageAccountName = console.ReadRequired(
            "Azure Storage account name",
            savedInputs.StorageAccountName,
            comment: "Use 3 to 24 lowercase letters or digits. The name must be globally unique.");
        if (!IsStorageAccountName(storageAccountName))
        {
            throw new ArgumentException("Azure Storage account name must contain 3 to 24 lowercase letters or digits.");
        }

        if (!IsServiceBusNamespaceName(serviceBusNamespaceName))
        {
            throw new ArgumentException("Service Bus namespace name must contain 6 to 50 letters, digits, or hyphens and cannot start or end with a hyphen.");
        }

        return new ProvisioningRequest(
            subscription.Id,
            resourceGroupName,
            region,
            serviceBusNamespaceName,
            storageAccountName,
            outputSubdirectory);
    }

    private static void ValidateLeafDirectoryName(string directoryName)
    {
        if (directoryName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            directoryName.Contains(Path.DirectorySeparatorChar) ||
            directoryName.Contains(Path.AltDirectorySeparatorChar) ||
            directoryName is "." or "..")
        {
            throw new ArgumentException("The configuration artifacts subdirectory must be a single valid directory name.");
        }
    }

    private static bool IsStorageAccountName(string value) =>
        value.Length is >= 3 and <= 24 &&
        value.All(character => (character is >= 'a' and <= 'z') || (character is >= '0' and <= '9'));

    private static bool IsServiceBusNamespaceName(string value) =>
        value.Length is >= 6 and <= 50 &&
        value[0] != '-' &&
        value[^1] != '-' &&
        value.All(character => char.IsAsciiLetterOrDigit(character) || character == '-');
}
