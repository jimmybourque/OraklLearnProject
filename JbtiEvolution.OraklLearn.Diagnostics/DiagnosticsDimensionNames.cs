namespace JbtiEvolution.OraklLearn.Diagnostics;

/// <summary>
/// Stable dimension names used by Kusto queries.
/// </summary>
public static class DiagnosticsDimensionNames
{
    /// <summary>Functional type of the processor that ran.</summary>
    public const string ProcessorType = "processor.type";

    /// <summary>Indicates that a metric represents a ratio.</summary>
    public const string MetricKind = "metric.kind";

    /// <summary>Business message added to a tracked exception.</summary>
    public const string ErrorMessage = "error.message";

    /// <summary>HTTP method of an API request.</summary>
    public const string HttpMethod = "http.method";

    /// <summary>Display name attached to a user activity event.</summary>
    public const string UserDisplayName = "user.display_name";

    /// <summary>Username attached to a user activity event.</summary>
    public const string UserName = "user.username";
}
