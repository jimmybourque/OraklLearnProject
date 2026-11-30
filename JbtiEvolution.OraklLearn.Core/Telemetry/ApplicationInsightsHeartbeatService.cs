using Microsoft.ApplicationInsights;
using Microsoft.Extensions.Hosting;

namespace JbtiEvolution.OraklLearn.Core.Telemetry;

/// <summary>
/// Emits a low-volume heartbeat for a running OraklLearn host.
/// Application Insights enriches the metric with the configured role name and
/// runtime instance, which lets the operations workbook list active instances.
/// </summary>
public sealed class ApplicationInsightsHeartbeatService(TelemetryClient telemetryClient) : BackgroundService
{
    /// <summary>The stable custom metric name used by the operations workbook.</summary>
    public const string MetricName = "orakllearn.instance.heartbeat";

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);
    private static readonly Dictionary<string, string> InstanceProperties = new(StringComparer.Ordinal)
    {
        ["instance.name"] = Environment.MachineName,
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        TrackHeartbeat();

        using var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                TrackHeartbeat();
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // A normal application shutdown does not need another heartbeat.
        }
    }

    private void TrackHeartbeat() => telemetryClient.TrackMetric(MetricName, 1, InstanceProperties);
}
