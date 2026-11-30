using JbtiEvolution.OraklLearn.Diagnostics.Models;

namespace JbtiEvolution.OraklLearn.Diagnostics.Services;

/// <summary>
/// Reads Application Insights statistics from the associated Log Analytics workspace.
/// </summary>
public interface IApplicationInsightsQueryService
{
    /// <summary>
    /// Returns the cumulative count for each processor type over the specified period.
    /// </summary>
    Task<IReadOnlyList<ProcessorCounterTotal>> GetCounterTotalsByProcessorTypeAsync(
        string metricName,
        TimeSpan period,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the weighted rate calculated from metrics sent by <see cref="IApplicationInsightsDiagnostics.TrackRate"/>.
    /// </summary>
    Task<IReadOnlyList<RateTotal>> GetRateTotalsByProcessorTypeAsync(
        string rateName,
        TimeSpan period,
        CancellationToken cancellationToken = default);
}
