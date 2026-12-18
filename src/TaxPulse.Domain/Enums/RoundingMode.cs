namespace TaxPulse.Domain.Enums;

/// <summary>
/// Per-jurisdiction rounding behaviour applied to each tax component before
/// it is summed into the invoice total. Mirrors real-world statutory rounding
/// rules, which differ by country (e.g. India rounds the final liability,
/// several US use-tax jurisdictions round per line item).
/// </summary>
public enum RoundingMode
{
    /// <summary>Round each tax component independently (banker's rounding), then sum.</summary>
    RoundPerComponent = 0,

    /// <summary>Sum unrounded components first, round the total once.</summary>
    RoundOnTotal = 1,

    /// <summary>Always round up to the next minor currency unit (ceiling).</summary>
    RoundUp = 2,

    /// <summary>Always truncate toward zero (used by some use-tax regimes).</summary>
    Truncate = 3
}
