namespace JbtiEvolution.OraklLearn.Diagnostics.Services;

/// <summary>
/// Manual instrumentation facade for Application Insights.
/// </summary>
public interface IApplicationInsightsDiagnostics
{
    /// <summary>
    /// Adds a value to a custom counter.
    /// </summary>
    /// <param name="metricName">Stable metric name, for example <c>orakllearn.processor.executions</c>.</param>
    /// <param name="value">Increment to add. The default value is <c>1</c>.</param>
    /// <param name="dimensions">Low-cardinality dimensions only; never put user IDs or sensitive data here.</param>
    void TrackCounter(string metricName, double value = 1, IReadOnlyDictionary<string, string>? dimensions = null);

    /// <summary>
    /// Adds an execution of the specified processor to the common counter for all processors.
    /// </summary>
    void TrackProcessorExecution(string processorType, IReadOnlyDictionary<string, string>? dimensions = null);

    /// <summary>Adds a failed execution of the specified processor to the common error counter for all processors.</summary>
    void TrackProcessorExecutionError(string processorType, IReadOnlyDictionary<string, string>? dimensions = null);

    /// <summary>
    /// Records a ratio as a numerator, denominator, and percentage.
    /// </summary>
    /// <remarks>
    /// For example, <c>TrackRate("orakllearn.processor.success_rate", 97, 100)</c>.
    /// The <c>.numerator</c> and <c>.denominator</c> metrics allow Kusto queries to produce
    /// an exact weighted rate for any period.
    /// </remarks>
    void TrackRate(
        string rateName,
        double numerator,
        double denominator,
        IReadOnlyDictionary<string, string>? dimensions = null);

    /// <summary>
    /// Records a business event. An authenticated user ID, when provided, is stored in the telemetry user context
    /// rather than as a metric dimension.
    /// </summary>
    /// <param name="eventName">Stable event name.</param>
    /// <param name="properties">Optional event properties.</param>
    /// <param name="authenticatedUserId">Optional stable identifier of the authenticated user.</param>
    void TrackEvent(
        string eventName,
        IReadOnlyDictionary<string, string>? properties = null,
        string? authenticatedUserId = null);

    /// <summary>
    /// Records an error message in the <c>AppTraces</c> Log Analytics table.
    /// </summary>
    void TrackError(string message, IReadOnlyDictionary<string, string>? properties = null);

    /// <summary>
    /// Records an exception in the <c>AppExceptions</c> Log Analytics table.
    /// </summary>
    void TrackException(
        Exception exception,
        string? message = null,
        IReadOnlyDictionary<string, string>? properties = null);
}
