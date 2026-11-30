namespace JbtiEvolution.OraklLearn.Diagnostics.Queries;

/// <summary>
/// Kusto queries ready to paste into a Log Analytics workspace linked to Application Insights.
/// </summary>
public static class ApplicationInsightsKustoQueries
{
    // Query to paste into Azure Portal > Log Analytics workspace > Logs.
    // Replace 15m with 5m, 1h, 1d, or 7d for the required period.
    // Returns the cumulative execution count for ALL processors, grouped by processor.type.
    public const string ProcessorExecutionTotalsLast15Minutes = """
        let lookback = 15m;
        let metricName = "orakllearn.processor.executions";
        AppMetrics
        | where TimeGenerated >= ago(lookback)
        | where Name == metricName
        | extend processorType = tostring(Properties["processor.type"])
        | summarize total = sum(Sum) by processorType
        | order by total desc
        """;

    // Query to paste into Azure Portal > Log Analytics workspace > Logs.
    // Replace 1d and 15m with the appropriate values (for example, 5m/1m or 7d/1h).
    // Displays the execution rate of each processor type over time.
    public const string ProcessorExecutionRateLastDay = """
        let lookback = 1d;
        let binSize = 15m;
        let metricName = "orakllearn.processor.executions";
        AppMetrics
        | where TimeGenerated >= ago(lookback)
        | where Name == metricName
        | extend processorType = tostring(Properties["processor.type"])
        | summarize executions = sum(Sum) by bin(TimeGenerated, binSize), processorType
        | order by TimeGenerated asc
        | render timechart
        """;

    // Query to paste into Azure Portal > Log Analytics workspace > Logs.
    // TrackRate("orakllearn.processor.success_rate", numerator, denominator) creates the three metrics used here.
    // Replace 1d with 5m, 15m, 1h, 7d, and so on. The result is an exact weighted rate, not an average of percentages.
    public const string ProcessorSuccessRateLastDay = """
        let lookback = 1d;
        let rateName = "orakllearn.processor.success_rate";
        let numeratorMetric = strcat(rateName, ".numerator");
        let denominatorMetric = strcat(rateName, ".denominator");
        AppMetrics
        | where TimeGenerated >= ago(lookback)
        | where Name in (numeratorMetric, denominatorMetric)
        | extend processorType = tostring(Properties["processor.type"])
        | summarize numerator = sumif(Sum, Name == numeratorMetric), denominator = sumif(Sum, Name == denominatorMetric) by processorType
        | extend ratePercent = iff(denominator == 0, todouble(null), 100.0 * numerator / denominator)
        | project processorType, numerator, denominator, ratePercent
        | order by ratePercent desc
        """;

    // Query to paste into Azure Portal > Log Analytics workspace > Logs.
    // Returns messages sent through TrackError for the specified period.
    public const string ErrorsLastDay = """
        let lookback = 1d;
        AppTraces
        | where TimeGenerated >= ago(lookback)
        | where SeverityLevel >= 3
        | summarize occurrences = sum(ItemCount) by Message
        | order by occurrences desc
        """;

    // Query to paste into Azure Portal > Log Analytics workspace > Logs.
    // Returns the most frequent exceptions for the specified period.
    public const string ExceptionsLastDay = """
        let lookback = 1d;
        AppExceptions
        | where TimeGenerated >= ago(lookback)
        | summarize occurrences = sum(ItemCount) by ExceptionType, OuterMessage
        | order by occurrences desc
        """;

    /// <summary>
    /// Creates the query without a time filter. The SDK safely passes the period to Azure Monitor.
    /// </summary>
    public static string CreateCounterTotalsByProcessorTypeQuery(string metricName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(metricName);

        return $$"""
            AppMetrics
            | where Name == "{{EscapeKustoString(metricName)}}"
            | extend ProcessorType = tostring(Properties["processor.type"])
            | summarize Total = sum(Sum) by ProcessorType
            | order by Total desc
            """;
    }

    /// <summary>
    /// Creates the query without a time filter for the weighted rate produced by <c>TrackRate</c>.
    /// </summary>
    public static string CreateRateTotalsByProcessorTypeQuery(string rateName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rateName);

        var numeratorMetric = EscapeKustoString(rateName + ".numerator");
        var denominatorMetric = EscapeKustoString(rateName + ".denominator");

        return $$"""
            let numeratorMetric = "{{numeratorMetric}}";
            let denominatorMetric = "{{denominatorMetric}}";
            AppMetrics
            | where Name in (numeratorMetric, denominatorMetric)
            | extend ProcessorType = tostring(Properties["processor.type"])
            | summarize Numerator = sumif(Sum, Name == numeratorMetric), Denominator = sumif(Sum, Name == denominatorMetric) by ProcessorType
            | extend RatePercent = iff(Denominator == 0, todouble(null), 100.0 * Numerator / Denominator)
            | order by RatePercent desc
            """;
    }

    private static string EscapeKustoString(string value) => value.Replace("\"", "\\\"", StringComparison.Ordinal);
}
