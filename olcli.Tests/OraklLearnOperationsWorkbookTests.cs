using System.Text.Json;
using OraklLearnCli.Azure;
using Xunit;

namespace OraklLearnCli.Azure.Tests;

public sealed class OraklLearnOperationsWorkbookTests
{
    private const string ApplicationInsightsResourceId =
        "/subscriptions/86a1dc9b-5b4d-4d26-a5bd-6f591ed5ad4b/resourceGroups/orakllearn-test/providers/Microsoft.Insights/components/orakllearn-test-insights";
    private const string WorkspaceResourceId =
        "/subscriptions/86a1dc9b-5b4d-4d26-a5bd-6f591ed5ad4b/resourceGroups/orakllearn-test/providers/Microsoft.OperationalInsights/workspaces/orakllearn-test-logs";
    private const string EnvironmentPrefix = "TEST";

    [Fact]
    public void Creates_a_valid_workbook_with_the_operations_visualizations()
    {
        var serializedData = OraklLearnOperationsWorkbook.CreateSerializedData(
            ApplicationInsightsResourceId,
            WorkspaceResourceId,
            EnvironmentPrefix);

        using var workbook = JsonDocument.Parse(serializedData);
        var root = workbook.RootElement;
        var items = root.GetProperty("items");

        Assert.Equal("Notebook/1.0", root.GetProperty("version").GetString());
        Assert.False(root.GetProperty("isLocked").GetBoolean());
        Assert.Equal(ApplicationInsightsResourceId, root.GetProperty("fallbackResourceIds")[0].GetString());
        Assert.Equal("TEST - OraklLearn Operations Dashboard", OraklLearnOperationsWorkbook.CreateDisplayName("test"));
        Assert.Equal(9, items.GetArrayLength());
        Assert.Contains(
            "Environment: TEST",
            items[0].GetProperty("content").GetProperty("json").GetString());
        Assert.Contains(
            "Logo_OraklLearn.png",
            items[0].GetProperty("content").GetProperty("json").GetString());
        Assert.Contains(
            "style=\"width: 25%; height: auto;\"",
            items[0].GetProperty("content").GetProperty("json").GetString());

        var queryItems = EnumerateQueryItems(items).ToArray();

        Assert.Equal(11, queryItems.Length);
        Assert.Contains(queryItems, item => item.GetProperty("content").GetProperty("title").GetString() == "Live Application Health");
        Assert.Contains(queryItems, item => item.GetProperty("content").GetProperty("title").GetString() == "Service Health — Latest Heartbeat");
        Assert.Contains(queryItems, item => item.GetProperty("content").GetProperty("title").GetString() == "Heartbeat Activity — Last 24 Hours");
        Assert.Contains(queryItems, item => item.GetProperty("content").GetProperty("title").GetString() == "Processor Executions — Last 7 Days");
        Assert.Contains(queryItems, item => item.GetProperty("content").GetProperty("title").GetString() == "Processor Execution Errors — Last 7 Days");
        Assert.Contains(queryItems, item => item.GetProperty("content").GetProperty("title").GetString() == "Success — 7 Days");
        Assert.Contains(queryItems, item => item.GetProperty("content").GetProperty("title").GetString() == "Success — 24 Hours");
        Assert.Contains(queryItems, item => item.GetProperty("content").GetProperty("title").GetString() == "Errors — 7 Days");
        Assert.Contains(queryItems, item => item.GetProperty("content").GetProperty("title").GetString() == "Errors — 24 Hours");
        Assert.Contains(queryItems, item => item.GetProperty("content").GetProperty("title").GetString() == "Top 20 Users — Daily API Calls (Last 7 Days)");
        Assert.Contains(queryItems, item => item.GetProperty("content").GetProperty("title").GetString() == "Anonymous API Calls — Hourly (Last 7 Days)");

        var processorPieChartGroup = items.EnumerateArray().Single(item =>
            item.GetProperty("name").GetString() == "processor-execution-pie-charts");
        Assert.Equal(12, processorPieChartGroup.GetProperty("type").GetInt32());
        Assert.Equal("Processor Executions", processorPieChartGroup.GetProperty("content").GetProperty("title").GetString());
        Assert.Equal(4, processorPieChartGroup.GetProperty("content").GetProperty("items").GetArrayLength());
        Assert.True(processorPieChartGroup.GetProperty("styleSettings").GetProperty("showBorder").GetBoolean());
        var pieChartTitles = processorPieChartGroup.GetProperty("content").GetProperty("items")
            .EnumerateArray()
            .Select(item => item.GetProperty("content").GetProperty("title").GetString())
            .ToArray();
        Assert.Equal(
            new[] { "Success — 24 Hours", "Success — 7 Days", "Errors — 24 Hours", "Errors — 7 Days" },
            pieChartTitles);

        Assert.All(queryItems, item =>
        {
            var content = item.GetProperty("content");
            Assert.Equal(WorkspaceResourceId, content.GetProperty("crossComponentResources")[0].GetString());
            Assert.Equal("microsoft.operationalinsights/workspaces", content.GetProperty("resourceType").GetString());
        });

        var processorTimeSeries = queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Processor Executions — Last 7 Days")
            .GetProperty("content").GetProperty("query").GetString();
        Assert.NotNull(processorTimeSeries);
        Assert.Contains("make-series executions = sum(executions) default = 0", processorTimeSeries);
        Assert.Contains("BookGeneratorProcessor", processorTimeSeries);
        Assert.Contains("TextExpansionProcessor", processorTimeSeries);
        var processorTimeSeriesContent = queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Processor Executions — Last 7 Days")
            .GetProperty("content");
        Assert.Equal("100", queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Processor Executions — Last 7 Days")
            .GetProperty("customWidth").GetString());
        Assert.Equal(1, processorTimeSeriesContent.GetProperty("size").GetInt32());

        var processorPieChartContent = queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Success — 7 Days")
            .GetProperty("content");
        Assert.Equal("25", queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Success — 7 Days")
            .GetProperty("customWidth").GetString());
        Assert.Equal(1, processorPieChartContent.GetProperty("size").GetInt32());
        Assert.False(processorPieChartContent.GetProperty("chartSettings").GetProperty("showLegend").GetBoolean());
        Assert.False(processorPieChartContent.GetProperty("chartSettings").GetProperty("showMetrics").GetBoolean());
        Assert.Contains("TimeGenerated >= ago(7d)", processorPieChartContent.GetProperty("query").GetString());

        var processorLast24HoursPieChartContent = queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Success — 24 Hours")
            .GetProperty("content");
        Assert.Equal("25", queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Success — 24 Hours")
            .GetProperty("customWidth").GetString());
        Assert.Equal(1, processorLast24HoursPieChartContent.GetProperty("size").GetInt32());
        Assert.False(processorLast24HoursPieChartContent.GetProperty("chartSettings").GetProperty("showLegend").GetBoolean());
        Assert.False(processorLast24HoursPieChartContent.GetProperty("chartSettings").GetProperty("showMetrics").GetBoolean());
        Assert.Contains("TimeGenerated >= ago(1d)", processorLast24HoursPieChartContent.GetProperty("query").GetString());

        var processorErrorTimeSeriesContent = queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Processor Execution Errors — Last 7 Days")
            .GetProperty("content");
        Assert.Equal("100", queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Processor Execution Errors — Last 7 Days")
            .GetProperty("customWidth").GetString());
        Assert.Contains("orakllearn.processor.execution_errors", processorErrorTimeSeriesContent.GetProperty("query").GetString());
        Assert.Contains("make-series errors = sum(errors) default = 0", processorErrorTimeSeriesContent.GetProperty("query").GetString());

        var processorErrorsPieChartContent = queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Errors — 7 Days")
            .GetProperty("content");
        Assert.Equal("25", queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Errors — 7 Days")
            .GetProperty("customWidth").GetString());
        Assert.Contains("TimeGenerated >= ago(7d)", processorErrorsPieChartContent.GetProperty("query").GetString());
        Assert.False(processorErrorsPieChartContent.GetProperty("chartSettings").GetProperty("showLegend").GetBoolean());
        Assert.False(processorErrorsPieChartContent.GetProperty("chartSettings").GetProperty("showMetrics").GetBoolean());

        var processorErrorsLast24HoursPieChartContent = queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Errors — 24 Hours")
            .GetProperty("content");
        Assert.Equal("25", queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Errors — 24 Hours")
            .GetProperty("customWidth").GetString());
        Assert.Contains("TimeGenerated >= ago(1d)", processorErrorsLast24HoursPieChartContent.GetProperty("query").GetString());
        Assert.False(processorErrorsLast24HoursPieChartContent.GetProperty("chartSettings").GetProperty("showLegend").GetBoolean());
        Assert.False(processorErrorsLast24HoursPieChartContent.GetProperty("chartSettings").GetProperty("showMetrics").GetBoolean());

        var activeInstancesContent = queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Service Health — Latest Heartbeat")
            .GetProperty("content");
        Assert.Equal("table", activeInstancesContent.GetProperty("visualization").GetString());
        Assert.Equal(43_200_000, activeInstancesContent.GetProperty("timeContext").GetProperty("durationMs").GetInt64());
        Assert.Equal(18, activeInstancesContent.GetProperty("gridSettings").GetProperty("formatters")[0].GetProperty("formatter").GetInt32());
        var statusThresholds = activeInstancesContent.GetProperty("gridSettings").GetProperty("formatters")[0]
            .GetProperty("formatOptions").GetProperty("thresholdsGrid");
        Assert.Equal("success", statusThresholds[0].GetProperty("representation").GetString());
        Assert.Equal("warning", statusThresholds[1].GetProperty("representation").GetString());
        Assert.Equal("critical", statusThresholds[2].GetProperty("representation").GetString());

        var activeInstances = activeInstancesContent.GetProperty("query").GetString();
        Assert.NotNull(activeInstances);
        Assert.Contains("TimeGenerated >= ago(12h)", activeInstances);
        Assert.Contains("orakllearn.instance.heartbeat", activeInstances);
        Assert.Contains("LastHeartbeat > ago(2m)", activeInstances);
        Assert.Contains("LastHeartbeat > ago(3m)", activeInstances);
        Assert.Contains("ExpectedReplicaCount:int", activeInstances);
        Assert.Contains("\"generator-slow\", 2", activeInstances);
        Assert.Contains("InstanceRank = row_number(1, prev(Service) != Service)", activeInstances);
        Assert.Contains("RunningInstances = count() by Service", activeInstances);

        var healthSummaryContent = queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Live Application Health")
            .GetProperty("content");
        Assert.Equal("tiles", healthSummaryContent.GetProperty("visualization").GetString());
        Assert.Equal(1, healthSummaryContent.GetProperty("size").GetInt32());
        Assert.Equal("auto", healthSummaryContent.GetProperty("tileSettings").GetProperty("size").GetString());
        var healthSummary = healthSummaryContent.GetProperty("query").GetString();
        Assert.NotNull(healthSummary);
        Assert.Contains("Services Up", healthSummary);
        Assert.Contains("Running Instances", healthSummary);

        var heartbeatActivity = queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Heartbeat Activity — Last 24 Hours")
            .GetProperty("content").GetProperty("query").GetString();
        Assert.NotNull(heartbeatActivity);
        Assert.Contains("make-series Heartbeats = sum(Sum) default = 0", heartbeatActivity);
        var heartbeatChartSettings = queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Heartbeat Activity — Last 24 Hours")
            .GetProperty("content").GetProperty("chartSettings");
        Assert.False(heartbeatChartSettings.GetProperty("showMetrics").GetBoolean());
        Assert.Equal(1, queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Heartbeat Activity — Last 24 Hours")
            .GetProperty("content").GetProperty("size").GetInt32());

        var anonymousApiCalls = queryItems.Single(item =>
            item.GetProperty("content").GetProperty("title").GetString() == "Anonymous API Calls — Hourly (Last 7 Days)")
            .GetProperty("content").GetProperty("query").GetString();
        Assert.NotNull(anonymousApiCalls);
        Assert.Contains("isempty(UserAuthenticatedId)", anonymousApiCalls);
        Assert.Contains("make-series anonymousApiCallCount = count() default = 0", anonymousApiCalls);
    }

    [Fact]
    public void Generates_the_same_definition_on_every_run_for_the_same_resource()
    {
        var first = OraklLearnOperationsWorkbook.CreateSerializedData(
            ApplicationInsightsResourceId,
            WorkspaceResourceId,
            EnvironmentPrefix);
        var second = OraklLearnOperationsWorkbook.CreateSerializedData(
            ApplicationInsightsResourceId,
            WorkspaceResourceId,
            EnvironmentPrefix);

        Assert.Equal(first, second);
        Assert.True(OraklLearnOperationsWorkbook.HasExpectedContent(first, second));
        Assert.True(Guid.TryParse(OraklLearnOperationsWorkbook.ResourceName, out _));
    }

    [Fact]
    public void Does_not_treat_invalid_or_changed_content_as_current()
    {
        var expected = OraklLearnOperationsWorkbook.CreateSerializedData(
            ApplicationInsightsResourceId,
            WorkspaceResourceId,
            EnvironmentPrefix);

        Assert.False(OraklLearnOperationsWorkbook.HasExpectedContent("not-json", expected));
        Assert.False(OraklLearnOperationsWorkbook.HasExpectedContent("{}", expected));
    }

    private static IEnumerable<JsonElement> EnumerateQueryItems(JsonElement items)
    {
        foreach (var item in items.EnumerateArray())
        {
            if (item.GetProperty("type").GetInt32() == 3)
            {
                yield return item;
                continue;
            }

            if (item.GetProperty("type").GetInt32() == 12 &&
                item.GetProperty("content").TryGetProperty("items", out var groupItems))
            {
                foreach (var queryItem in EnumerateQueryItems(groupItems))
                {
                    yield return queryItem;
                }
            }
        }
    }
}
