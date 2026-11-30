using Azure.Core;
using Azure.Identity;
using Azure.Monitor.Query.Logs;
using JbtiEvolution.OraklLearn.Diagnostics.Configuration;
using JbtiEvolution.OraklLearn.Diagnostics.Services;
using Microsoft.Extensions.DependencyInjection;

namespace JbtiEvolution.OraklLearn.Diagnostics;

/// <summary>
/// Registers Application Insights diagnostic services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds the telemetry emission facade and the Log Analytics result reader.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Call <c>AddApplicationInsightsTelemetry()</c> before this method to provide the
    /// <c>TelemetryClient</c> used by <see cref="IApplicationInsightsDiagnostics"/>.
    /// </para>
    /// <para>
    /// In production, assign the <c>Log Analytics Reader</c> role on the workspace to the application's
    /// managed identity. In development, <see cref="DefaultAzureCredential"/> uses the signed-in Azure identity.
    /// </para>
    /// </remarks>
    public static IServiceCollection AddOraklLearnDiagnostics(
        this IServiceCollection services,
        Action<AzureAppInsightsDiagnosticsOptions>? configure = null,
        TokenCredential? credential = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new AzureAppInsightsDiagnosticsOptions();
        configure?.Invoke(options);

        services.AddSingleton(options);
        services.AddSingleton<IApplicationInsightsDiagnostics, ApplicationInsightsDiagnostics>();
        services.AddSingleton(new LogsQueryClient(credential ?? new DefaultAzureCredential()));
        services.AddSingleton<IApplicationInsightsQueryService, ApplicationInsightsQueryService>();

        return services;
    }
}
