namespace JbtiEvolution.OraklLearn.Diagnostics.Configuration;

/// <summary>
/// Configuration required only to read statistics from application code.
/// </summary>
public sealed class AzureAppInsightsDiagnosticsOptions
{
    /// <summary>
    /// ID of the Log Analytics workspace linked to the Application Insights resource.
    /// </summary>
    public string? WorkspaceId { get; set; }

}
