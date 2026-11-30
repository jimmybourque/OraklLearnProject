namespace OraklLearnCli.Azure;

internal sealed record EntraApplicationRegistrationOptions
{
    public EntraApplicationRegistrationOptions(string prefix)
    {
        Prefix = prefix.ToUpperInvariant();
    }

    public string Prefix { get; }

    public string FrontendDisplayName => $"{Prefix}-ORAKLLEARN-FRONTEND";

    public string CatalogDisplayName => $"{Prefix}-ORAKLLEARN-CATALOG";
}

internal static class EntraApplicationRegistrationPrompter
{
    public static EntraApplicationRegistrationOptions Collect(
        ProvisioningConsole console,
        SavedUserInputs savedInputs)
    {
        console.WriteSection(
            "Microsoft Entra ID app registrations",
            "OraklLearn detects and reuses existing registrations, or initializes missing registrations.");
        var prefix = console.ReadRequired(
            "App registration name prefix",
            savedInputs.EntraApplicationRegistrationPrefix,
            "The tool looks for <prefix>-ORAKLLEARN-FRONTEND and <prefix>-ORAKLLEARN-CATALOG.");
        var options = new EntraApplicationRegistrationOptions(prefix);
        console.WriteProgress($"Looking for '{options.FrontendDisplayName}' and '{options.CatalogDisplayName}'.");
        return options;
    }

    public static void ConfirmInitializationRights(
        ProvisioningConsole console,
        EntraApplicationRegistrationOptions options)
    {
        console.WriteWarning(
            "Required Microsoft Entra roles: Application Administrator or Cloud Application Administrator " +
            "to manage registrations, service principals, API scopes, app roles, and secrets.");
        console.WriteWarning(
            $"Privileged Role Administrator or Global Administrator is required to grant tenant-wide " +
            $"administrator consent for the {options.CatalogDisplayName} delegated scope.");

        if (!console.ReadYesNo(
                "Do you have the required Microsoft Entra roles (y/n)",
                comment: $"{options.FrontendDisplayName} and {options.CatalogDisplayName} do not exist and will be initialized."))
        {
            throw new InvalidOperationException(
                "Microsoft Entra permissions are required before OraklLearn can initialize app registrations.");
        }
    }
}
