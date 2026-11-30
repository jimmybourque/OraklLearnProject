# JbtiEvolution.OraklLearn.Diagnostics

Shared manual Application Insights instrumentation and Log Analytics statistics reader.

## Setup

After `AddApplicationInsightsTelemetry()`, register the diagnostics layer:

```csharp
builder.Services.AddOraklLearnDiagnostics(options =>
{
    options.WorkspaceId = builder.Configuration["ApplicationInsights:WorkspaceId"];
});
```

`ApplicationInsights:WorkspaceId` is the ID of the Log Analytics workspace linked to the Application Insights resource. To query statistics in production, the application's managed identity needs the **Log Analytics Reader** role on that workspace.

## Manual usage

```csharp
public sealed class MyProcessor(IApplicationInsightsDiagnostics diagnostics)
{
    public void Execute()
    {
        diagnostics.TrackProcessorExecution("epub");
    }

    public void ReportBatchResult(int successfulExecutions, int totalExecutions)
    {
        diagnostics.TrackRate("orakllearn.processor.success_rate", successfulExecutions, totalExecutions,
            new Dictionary<string, string> { [DiagnosticsDimensionNames.ProcessorType] = "epub" });
    }
}
```

Use only low-cardinality dimensions (types, states, regions). Do not use book IDs, user IDs, request IDs, or sensitive information as dimensions.

## Reading data for the administration portal

```csharp
var totals = await queryService.GetCounterTotalsByProcessorTypeAsync(
    DiagnosticsMetricNames.ProcessorExecutions,
    TimeSpan.FromDays(7),
    cancellationToken);
```

Kusto queries ready to paste into Azure Portal are documented as comments in `Queries/ApplicationInsightsKustoQueries.cs`.

## User API activity

The user portal emits `orakllearn.user.activity.api_requests` for every `/api` request. The counter intentionally
is not split by user: metrics must not contain user IDs or other personal data. The accompanying
`orakllearn.user.activity.api_request` event stores the authenticated user ID in its telemetry context when the
configured claim is present. It also stores the configured username and display name as event properties. To graph
the activity rate in Azure Monitor, use the total requests per time interval:

```kusto
AppMetrics
| where Name == "orakllearn.user.activity.api_requests"
| summarize apiRequests = sum(Sum) by bin(TimeGenerated, 1h)
| order by TimeGenerated asc
```

To inspect activity by authenticated user, query the corresponding events:

```kusto
AppEvents
| where Name == "orakllearn.user.activity.api_request"
| where isnotempty(UserAuthenticatedId)
| extend
    userName = tostring(Properties["user.username"]),
    displayName = tostring(Properties["user.display_name"])
| summarize apiRequests = count() by userId = UserAuthenticatedId, userName, displayName
| order by apiRequests desc
```
