using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace OraklLearnCli.Azure;

/// <summary>
/// Defines the shared Azure Monitor workbook provisioned for an OraklLearn instance.
/// Keeping the definition in code makes dashboard deployment part of <c>ol</c>'s
/// idempotent infrastructure provisioning rather than a manual portal operation.
/// </summary>
internal static class OraklLearnOperationsWorkbook
{
    internal const string ResourceName = "58a3e7bb-3cf0-4b62-b8ed-aaf57f3d5b4a";
    internal const string DisplayNameSuffix = "OraklLearn Operations Dashboard";
    internal const string Version = "Notebook/1.0";

    private const string OraklLearnLogoUrl =
        "https://raw.githubusercontent.com/jimmybourque/OraklLearnProject/main/JbtiEvolution.OraklLearn.Renderers.Pdf/Resources/Logo_OraklLearn.png";
    private const long LastSevenDaysInMilliseconds = 604_800_000;
    private const long LastTwelveHoursInMilliseconds = 43_200_000;
    private const long LastTwentyFourHoursInMilliseconds = 86_400_000;
    private const string QueryDirectoryName = "resources";
    private const string OperationsWorkbookQueryDirectoryName = "operations-workbook";
    private const string ProcessorExecutionsTimeSeriesQueryFileName = "processor-executions-time-series.txt";
    private const string ProcessorExecutionsPieChartQueryFileName = "processor-executions-pie-chart.txt";
    private const string ProcessorExecutionsLast24HoursPieChartQueryFileName = "processor-executions-last-24-hours-pie-chart.txt";
    private const string ProcessorExecutionErrorsTimeSeriesQueryFileName = "processor-execution-errors-time-series.txt";
    private const string ProcessorExecutionErrorsPieChartQueryFileName = "processor-execution-errors-7-days-pie-chart.txt";
    private const string ProcessorExecutionErrorsLast24HoursPieChartQueryFileName = "processor-execution-errors-last-24-hours-pie-chart.txt";
    private const string TopUsersTimeSeriesQueryFileName = "top-users-api-calls-time-series.txt";
    private const string AnonymousApiCallsTimeSeriesQueryFileName = "anonymous-api-calls-time-series.txt";
    private const string ActiveInstancesQueryFileName = "active-instances-last-five-minutes.txt";
    private const string ApplicationHealthSummaryQueryFileName = "application-health-summary.txt";
    private const string ApplicationHeartbeatActivityQueryFileName = "application-heartbeat-activity.txt";

    /// <summary>
    /// Creates the serialized workbook payload associated with the provisioned
    /// Application Insights resource and querying its provisioned Log Analytics workspace.
    /// </summary>
    internal static string CreateSerializedData(
        string applicationInsightsResourceId,
        string workspaceResourceId,
        string environmentPrefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationInsightsResourceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(workspaceResourceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(environmentPrefix);

        var processorExecutionsTimeSeriesQuery = LoadQuery(ProcessorExecutionsTimeSeriesQueryFileName);
        var processorExecutionsPieChartQuery = LoadQuery(ProcessorExecutionsPieChartQueryFileName);
        var processorExecutionsLast24HoursPieChartQuery = LoadQuery(ProcessorExecutionsLast24HoursPieChartQueryFileName);
        var processorExecutionErrorsTimeSeriesQuery = LoadQuery(ProcessorExecutionErrorsTimeSeriesQueryFileName);
        var processorExecutionErrorsPieChartQuery = LoadQuery(ProcessorExecutionErrorsPieChartQueryFileName);
        var processorExecutionErrorsLast24HoursPieChartQuery = LoadQuery(ProcessorExecutionErrorsLast24HoursPieChartQueryFileName);
        var topUsersTimeSeriesQuery = LoadQuery(TopUsersTimeSeriesQueryFileName);
        var anonymousApiCallsTimeSeriesQuery = LoadQuery(AnonymousApiCallsTimeSeriesQueryFileName);
        var activeInstancesQuery = LoadQuery(ActiveInstancesQueryFileName);
        var applicationHealthSummaryQuery = LoadQuery(ApplicationHealthSummaryQueryFileName);
        var applicationHeartbeatActivityQuery = LoadQuery(ApplicationHeartbeatActivityQueryFileName);

        var items = new object[]
        {
            new
            {
                type = 1,
                content = new
                {
                    json = $"<img src=\"{OraklLearnLogoUrl}\" alt=\"OrakLearn logo\" style=\"width: 25%; height: auto;\" />\n\n# OrakLearn Operations Dashboard\n## Environment: {environmentPrefix}",
                },
                name = "dashboard-header",
            },
            CreateQueryItem(
                name: "application-health-summary",
                title: "Live Application Health",
                query: applicationHealthSummaryQuery,
                visualization: "tiles",
                workspaceResourceId: workspaceResourceId,
                customWidth: "100",
                timeContextDurationMilliseconds: LastTwelveHoursInMilliseconds,
                noDataMessage: "No instance heartbeat was received within the last twelve hours.",
                tileSettings: CreateHealthSummaryTileSettings(),
                size: 1),
            CreateQueryItem(
                name: "active-instances-last-five-minutes",
                title: "Service Health — Latest Heartbeat",
                query: activeInstancesQuery,
                visualization: "table",
                workspaceResourceId: workspaceResourceId,
                customWidth: "100",
                timeContextDurationMilliseconds: LastTwelveHoursInMilliseconds,
                noDataMessage: "No instance heartbeat was received within the last twelve hours.",
                gridSettings: CreateInstanceHealthGridSettings()),
            CreateQueryItem(
                name: "application-heartbeat-activity",
                title: "Heartbeat Activity — Last 24 Hours",
                query: applicationHeartbeatActivityQuery,
                visualization: "timechart",
                workspaceResourceId: workspaceResourceId,
                customWidth: "100",
                timeContextDurationMilliseconds: LastTwentyFourHoursInMilliseconds,
                noDataMessage: "No instance heartbeat was received within the last twelve hours.",
                chartSettings: new { showMetrics = false },
                size: 1),
            CreateQueryItem(
                name: "processor-executions-time-series",
                title: "Processor Executions — Last 7 Days",
                query: processorExecutionsTimeSeriesQuery,
                visualization: "timechart",
                workspaceResourceId: workspaceResourceId,
                customWidth: "100",
                size: 1),
            CreateQueryItem(
                name: "processor-execution-errors-time-series",
                title: "Processor Execution Errors — Last 7 Days",
                query: processorExecutionErrorsTimeSeriesQuery,
                visualization: "timechart",
                workspaceResourceId: workspaceResourceId,
                customWidth: "100",
                size: 1),
            CreateGroupItem(
                name: "processor-execution-pie-charts",
                title: "Processor Executions",
                CreateQueryItem(
                    name: "processor-executions-by-type-last-24-hours",
                    title: "Success — 24 Hours",
                    query: processorExecutionsLast24HoursPieChartQuery,
                    visualization: "piechart",
                    workspaceResourceId: workspaceResourceId,
                    customWidth: "25",
                    chartSettings: new { showLegend = false, showMetrics = false },
                    size: 1),
                CreateQueryItem(
                    name: "processor-executions-by-type",
                    title: "Success — 7 Days",
                    query: processorExecutionsPieChartQuery,
                    visualization: "piechart",
                    workspaceResourceId: workspaceResourceId,
                    customWidth: "25",
                    chartSettings: new { showLegend = false, showMetrics = false },
                    size: 1),
                CreateQueryItem(
                    name: "processor-execution-errors-by-type-last-24-hours",
                    title: "Errors — 24 Hours",
                    query: processorExecutionErrorsLast24HoursPieChartQuery,
                    visualization: "piechart",
                    workspaceResourceId: workspaceResourceId,
                    customWidth: "25",
                    chartSettings: new { showLegend = false, showMetrics = false },
                    size: 1),
                CreateQueryItem(
                    name: "processor-execution-errors-by-type",
                    title: "Errors — 7 Days",
                    query: processorExecutionErrorsPieChartQuery,
                    visualization: "piechart",
                    workspaceResourceId: workspaceResourceId,
                    customWidth: "25",
                    chartSettings: new { showLegend = false, showMetrics = false },
                    size: 1)),
            CreateQueryItem(
                name: "top-users-api-calls",
                title: "Top 20 Users — Daily API Calls (Last 7 Days)",
                query: topUsersTimeSeriesQuery,
                visualization: "timechart",
                workspaceResourceId: workspaceResourceId,
                customWidth: "50"),
            CreateQueryItem(
                name: "anonymous-api-calls",
                title: "Anonymous API Calls — Hourly (Last 7 Days)",
                query: anonymousApiCallsTimeSeriesQuery,
                visualization: "timechart",
                workspaceResourceId: workspaceResourceId,
                customWidth: "50"),
        };

        return JsonSerializer.Serialize(new
        {
            version = Version,
            items,
            isLocked = false,
            fallbackResourceIds = new[] { applicationInsightsResourceId },
        }, SerializationOptions);
    }

    /// <summary>Creates the friendly workbook name displayed in Azure Monitor.</summary>
    internal static string CreateDisplayName(string environmentPrefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(environmentPrefix);
        return $"{environmentPrefix.Trim().ToUpperInvariant()} - {DisplayNameSuffix}";
    }

    /// <summary>
    /// Compares serialized workbook JSON structurally so portal formatting changes do
    /// not cause an unnecessary write during a later <c>ol</c> execution.
    /// </summary>
    internal static bool HasExpectedContent(string? existingSerializedData, string expectedSerializedData)
    {
        if (string.IsNullOrWhiteSpace(existingSerializedData))
        {
            return false;
        }

        try
        {
            return JsonNode.DeepEquals(
                JsonNode.Parse(existingSerializedData),
                JsonNode.Parse(expectedSerializedData));
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static object CreateQueryItem(
        string name,
        string title,
        string query,
        string visualization,
        string workspaceResourceId,
        string customWidth,
        long timeContextDurationMilliseconds = LastSevenDaysInMilliseconds,
        string? noDataMessage = null,
        object? gridSettings = null,
        object? tileSettings = null,
        object? chartSettings = null,
        int size = 0) =>
        new
        {
            type = 3,
            content = new
            {
                version = "KqlItem/1.0",
                query,
                size,
                title,
                noDataMessage = noDataMessage ?? "No telemetry is available for the last seven days.",
                timeContext = new { durationMs = timeContextDurationMilliseconds },
                showRefreshButton = true,
                showExportToExcel = true,
                queryType = 0,
                resourceType = "microsoft.operationalinsights/workspaces",
                crossComponentResources = new[] { workspaceResourceId },
                visualization,
                gridSettings,
                tileSettings,
                chartSettings,
            },
            customWidth,
            name,
            styleSettings = new
            {
                maxWidth = "100",
                showBorder = true,
            },
        };

    private static object CreateGroupItem(string name, string title, params object[] items) =>
        new
        {
            type = 12,
            content = new
            {
                version = "NotebookGroup/1.0",
                groupType = "editable",
                title,
                items,
            },
            name,
            styleSettings = new
            {
                showBorder = true,
            },
        };

    private static object CreateInstanceHealthGridSettings() => new
    {
        formatters = new object[]
        {
            new
            {
                columnMatch = "Status",
                formatter = 18,
                formatOptions = new
                {
                    thresholdsOptions = "icons",
                    thresholdsGrid = new object[]
                    {
                        new { @operator = "==", thresholdValue = "Up", representation = "success", text = "{0}{1}" },
                        new { @operator = "==", thresholdValue = "Delayed", representation = "warning", text = "{0}{1}" },
                        new { @operator = "==", thresholdValue = "Down", representation = "critical", text = "{0}{1}" },
                        new { @operator = "Default", thresholdValue = (string?)null, representation = "Blank", text = "{0}{1}" },
                    },
                },
            },
            new { columnMatch = "LastHeartbeat", formatter = 6 },
        },
        filter = true,
        labelSettings = new object[]
        {
            new { columnId = "RunningInstances", label = "Running Instances" },
            new { columnId = "HeartbeatAgeMinutes", label = "Heartbeat Age (Minutes)" },
            new { columnId = "LastHeartbeat", label = "Last Heartbeat" },
        },
    };

    private static object CreateHealthSummaryTileSettings() => new
    {
        size = "auto",
        showBorder = true,
        titleContent = new
        {
            columnMatch = "Title",
            formatter = 1,
        },
        subtitleContent = new
        {
            columnMatch = "Status",
            formatter = 18,
            formatOptions = new
            {
                thresholdsOptions = "icons",
                thresholdsGrid = new object[]
                {
                    new { @operator = "==", thresholdValue = "Up", representation = "success", text = "{0}{1}" },
                    new { @operator = "==", thresholdValue = "Delayed", representation = "warning", text = "{0}{1}" },
                    new { @operator = "==", thresholdValue = "Down", representation = "critical", text = "{0}{1}" },
                },
            },
        },
        leftContent = new
        {
            columnMatch = "Value",
            formatter = 12,
            numberFormat = new
            {
                unit = 17,
                options = new
                {
                    style = "decimal",
                    useGrouping = false,
                    maximumFractionDigits = 0,
                },
            },
        },
    };

    private static string LoadQuery(string fileName)
    {
        var path = Path.Combine(
            AppContext.BaseDirectory,
            QueryDirectoryName,
            OperationsWorkbookQueryDirectoryName,
            fileName);
        if (!File.Exists(path))
        {
            throw new InvalidOperationException(
                $"Required operations-workbook query file '{path}' was not found.");
        }

        var query = File.ReadAllText(path).Trim();
        if (string.IsNullOrWhiteSpace(query))
        {
            throw new InvalidOperationException(
                $"Operations-workbook query file '{path}' is empty.");
        }

        return query;
    }

    private static readonly JsonSerializerOptions SerializationOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };
}
