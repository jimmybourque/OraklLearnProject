using Azure.Monitor.Query.Logs;
using JbtiEvolution.OraklLearn.Diagnostics.Configuration;
using JbtiEvolution.OraklLearn.Diagnostics.Models;
using JbtiEvolution.OraklLearn.Diagnostics.Queries;

namespace JbtiEvolution.OraklLearn.Diagnostics.Services;

/// <summary>
/// Executes the Kusto queries provided by <see cref="ApplicationInsightsKustoQueries"/>.
/// </summary>
public sealed class ApplicationInsightsQueryService(
    LogsQueryClient logsQueryClient,
    AzureAppInsightsDiagnosticsOptions options) : IApplicationInsightsQueryService
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<ProcessorCounterTotal>> GetCounterTotalsByProcessorTypeAsync(
        string metricName,
        TimeSpan period,
        CancellationToken cancellationToken = default)
    {
        ValidatePeriod(period);

        var response = await logsQueryClient.QueryWorkspaceAsync<ProcessorCounterTotal>(
            GetWorkspaceId(),
            ApplicationInsightsKustoQueries.CreateCounterTotalsByProcessorTypeQuery(metricName),
            new LogsQueryTimeRange(period),
            cancellationToken: cancellationToken);

        return response.Value;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RateTotal>> GetRateTotalsByProcessorTypeAsync(
        string rateName,
        TimeSpan period,
        CancellationToken cancellationToken = default)
    {
        ValidatePeriod(period);

        var response = await logsQueryClient.QueryWorkspaceAsync<RateTotal>(
            GetWorkspaceId(),
            ApplicationInsightsKustoQueries.CreateRateTotalsByProcessorTypeQuery(rateName),
            new LogsQueryTimeRange(period),
            cancellationToken: cancellationToken);

        return response.Value;
    }

    private string GetWorkspaceId()
    {
        if (string.IsNullOrWhiteSpace(options.WorkspaceId) || options.WorkspaceId == "__override__value__")
        {
            throw new InvalidOperationException(
                "ApplicationInsights:WorkspaceId must contain the ID of the Log Analytics workspace linked to Application Insights.");
        }

        return options.WorkspaceId;
    }

    private static void ValidatePeriod(TimeSpan period)
    {
        if (period <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(period), period, "The period must be greater than zero.");
        }
    }
}
