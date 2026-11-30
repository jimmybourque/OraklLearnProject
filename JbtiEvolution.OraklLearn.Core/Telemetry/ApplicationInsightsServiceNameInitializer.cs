using Microsoft.ApplicationInsights.Channel;
using Microsoft.ApplicationInsights.Extensibility;

namespace JbtiEvolution.OraklLearn.Core.Telemetry;

/// <summary>
/// Assigns a stable service name to every Application Insights telemetry item.
/// </summary>
public sealed class ApplicationInsightsServiceNameInitializer(string serviceName) : ITelemetryInitializer
{
    public void Initialize(ITelemetry telemetry)
    {
        telemetry.Context.Cloud.RoleName = serviceName;
    }
}
