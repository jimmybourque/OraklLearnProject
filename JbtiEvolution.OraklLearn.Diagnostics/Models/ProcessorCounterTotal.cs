namespace JbtiEvolution.OraklLearn.Diagnostics.Models;

/// <summary>
/// Cumulative counter result, grouped by processor type.
/// </summary>
public sealed class ProcessorCounterTotal
{
    /// <summary>Value of the <c>processor.type</c> dimension.</summary>
    public string ProcessorType { get; set; } = string.Empty;

    /// <summary>Cumulative sum for the requested period.</summary>
    public double Total { get; set; }
}
