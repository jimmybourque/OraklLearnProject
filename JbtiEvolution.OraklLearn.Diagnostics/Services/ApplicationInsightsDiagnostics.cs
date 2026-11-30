using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;

namespace JbtiEvolution.OraklLearn.Diagnostics.Services;

/// <summary>
/// Sends business counters, ratios, and errors to Application Insights.
/// </summary>
public sealed class ApplicationInsightsDiagnostics(TelemetryClient telemetryClient) : IApplicationInsightsDiagnostics
{
    private const string RateNumeratorSuffix = ".numerator";
    private const string RateDenominatorSuffix = ".denominator";
    private const string RatePercentSuffix = ".percent";

    /// <inheritdoc />
    public void TrackCounter(
        string metricName,
        double value = 1,
        IReadOnlyDictionary<string, string>? dimensions = null)
    {
        ValidateMetricName(metricName);
        ValidateNonNegativeFiniteValue(value, nameof(value));

        telemetryClient.TrackMetric(metricName, value, CreateProperties(dimensions));
    }

    /// <inheritdoc />
    public void TrackProcessorExecution(
        string processorType,
        IReadOnlyDictionary<string, string>? dimensions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(processorType);

        if (dimensions is null || dimensions.Count == 0)
        {
            // GetMetric preaggregates executions of the same type locally before sending them.
            // This is the standard path for this high-volume counter.
            telemetryClient
                .GetMetric(DiagnosticsMetricNames.ProcessorExecutions, DiagnosticsDimensionNames.ProcessorType)
                .TrackValue(1, processorType);
            return;
        }

        var properties = CreateProperties(dimensions);
        properties[DiagnosticsDimensionNames.ProcessorType] = processorType;

        // Optional dimensions create a different series. They remain supported,
        // but must be few and have low cardinality.
        TrackCounter(DiagnosticsMetricNames.ProcessorExecutions, 1, properties);
    }

    /// <inheritdoc />
    public void TrackProcessorExecutionError(
        string processorType,
        IReadOnlyDictionary<string, string>? dimensions = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(processorType);

        if (dimensions is null || dimensions.Count == 0)
        {
            telemetryClient
                .GetMetric(DiagnosticsMetricNames.ProcessorExecutionErrors, DiagnosticsDimensionNames.ProcessorType)
                .TrackValue(1, processorType);
            return;
        }

        var properties = CreateProperties(dimensions);
        properties[DiagnosticsDimensionNames.ProcessorType] = processorType;
        TrackCounter(DiagnosticsMetricNames.ProcessorExecutionErrors, 1, properties);
    }

    /// <inheritdoc />
    public void TrackRate(
        string rateName,
        double numerator,
        double denominator,
        IReadOnlyDictionary<string, string>? dimensions = null)
    {
        ValidateMetricName(rateName);
        ValidateNonNegativeFiniteValue(numerator, nameof(numerator));
        ValidateFiniteValue(denominator, nameof(denominator));

        if (denominator <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(denominator), denominator, "The denominator must be greater than zero.");
        }

        var properties = CreateProperties(dimensions);
        properties[DiagnosticsDimensionNames.MetricKind] = "rate";

        // These three measurements allow Kusto to calculate an exact weighted rate,
        // rather than an average of percentages.
        TrackCounter(rateName + RateNumeratorSuffix, numerator, properties);
        TrackCounter(rateName + RateDenominatorSuffix, denominator, properties);
        TrackCounter(rateName + RatePercentSuffix, numerator * 100d / denominator, properties);
    }

    /// <inheritdoc />
    public void TrackEvent(
        string eventName,
        IReadOnlyDictionary<string, string>? properties = null,
        string? authenticatedUserId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(eventName);

        var telemetry = new EventTelemetry(eventName);
        CopyProperties(properties, telemetry.Properties);

        if (!string.IsNullOrWhiteSpace(authenticatedUserId))
        {
            telemetry.Context.User.AuthenticatedUserId = authenticatedUserId;
        }

        telemetryClient.TrackEvent(telemetry);
    }

    /// <inheritdoc />
    public void TrackError(string message, IReadOnlyDictionary<string, string>? properties = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        var telemetry = new TraceTelemetry(message, SeverityLevel.Error);
        CopyProperties(properties, telemetry.Properties);
        telemetryClient.TrackTrace(telemetry);
    }

    /// <inheritdoc />
    public void TrackException(
        Exception exception,
        string? message = null,
        IReadOnlyDictionary<string, string>? properties = null)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var telemetry = new ExceptionTelemetry(exception)
        {
            SeverityLevel = SeverityLevel.Error
        };

        if (!string.IsNullOrWhiteSpace(message))
        {
            telemetry.Properties[DiagnosticsDimensionNames.ErrorMessage] = message;
        }

        CopyProperties(properties, telemetry.Properties);
        telemetryClient.TrackException(telemetry);
    }

    private static Dictionary<string, string> CreateProperties(IReadOnlyDictionary<string, string>? properties)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        CopyProperties(properties, result);
        return result;
    }

    private static void CopyProperties(
        IReadOnlyDictionary<string, string>? source,
        IDictionary<string, string> destination)
    {
        if (source is null)
        {
            return;
        }

        foreach (var (key, value) in source)
        {
            if (!string.IsNullOrWhiteSpace(key) && value is not null)
            {
                destination[key] = value;
            }
        }
    }

    private static void ValidateMetricName(string metricName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(metricName);
    }

    private static void ValidateNonNegativeFiniteValue(double value, string parameterName)
    {
        ValidateFiniteValue(value, parameterName);

        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "The value must be greater than or equal to zero.");
        }
    }

    private static void ValidateFiniteValue(double value, string parameterName)
    {
        if (!double.IsFinite(value))
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "The value must be a finite number.");
        }
    }
}
