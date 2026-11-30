namespace JbtiEvolution.OraklLearn.Diagnostics;

/// <summary>
/// Shared metric names. Use stable names to preserve dashboards and alerts.
/// </summary>
public static class DiagnosticsMetricNames
{
    /// <summary>Total execution count, split by the <c>processor.type</c> dimension.</summary>
    public const string ProcessorExecutions = "orakllearn.processor.executions";

    /// <summary>Total failed processor executions, split by the <c>processor.type</c> dimension.</summary>
    public const string ProcessorExecutionErrors = "orakllearn.processor.execution_errors";

    /// <summary>
    /// Total user portal API requests. Use the sum over a time interval to derive the API activity rate.
    /// </summary>
    public const string UserApiRequests = "orakllearn.user.activity.api_requests";
}
