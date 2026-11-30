namespace JbtiEvolution.OraklLearn.Diagnostics.Models;

/// <summary>
/// Weighted ratio result for the requested period.
/// </summary>
public sealed class RateTotal
{
    /// <summary>Value of the <c>processor.type</c> dimension, when provided.</summary>
    public string ProcessorType { get; set; } = string.Empty;

    /// <summary>Sum of the favorable values.</summary>
    public double Numerator { get; set; }

    /// <summary>Sum of the total values.</summary>
    public double Denominator { get; set; }

    /// <summary>Weighted ratio between 0 and 100 when the denominator is positive.</summary>
    public double? RatePercent { get; set; }
}
