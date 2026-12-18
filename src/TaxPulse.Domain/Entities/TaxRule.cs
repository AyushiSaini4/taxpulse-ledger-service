using TaxPulse.Domain.Common;
using TaxPulse.Domain.Enums;

namespace TaxPulse.Domain.Entities;

/// <summary>
/// A single effective-dated tax component rate owned by a Jurisdiction
/// (e.g. "CGST 9% effective 2017-07-01 onward", "LA County special district
/// 0.25% effective 2024-01-01 to 2024-12-31").
/// </summary>
public sealed class TaxRule : Entity
{
    private TaxRule() { } // EF Core

    private TaxRule(
        Guid id,
        Guid jurisdictionId,
        TaxComponentType componentType,
        decimal ratePercentage,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveToUtc)
        : base(id)
    {
        JurisdictionId = jurisdictionId;
        ComponentType = componentType;
        RatePercentage = ratePercentage;
        EffectiveFromUtc = effectiveFromUtc;
        EffectiveToUtc = effectiveToUtc;
    }

    public Guid JurisdictionId { get; private set; }
    public TaxComponentType ComponentType { get; private set; }

    /// <summary>Rate expressed as a percentage, e.g. 9.00m for 9%.</summary>
    public decimal RatePercentage { get; private set; }

    public DateTimeOffset EffectiveFromUtc { get; private set; }
    public DateTimeOffset? EffectiveToUtc { get; private set; }

    public static Result<TaxRule> Create(
        Guid jurisdictionId,
        TaxComponentType componentType,
        decimal ratePercentage,
        DateTimeOffset effectiveFromUtc,
        DateTimeOffset? effectiveToUtc = null)
    {
        if (ratePercentage < 0 || ratePercentage > 100)
            return Result.Failure<TaxRule>(Error.Validation("TaxRule.InvalidRate", "Tax rate must be between 0 and 100 percent."));

        if (effectiveToUtc is not null && effectiveToUtc <= effectiveFromUtc)
            return Result.Failure<TaxRule>(Error.Validation("TaxRule.InvalidDateRange", "EffectiveTo must be after EffectiveFrom."));

        return Result.Success(new TaxRule(Guid.NewGuid(), jurisdictionId, componentType, ratePercentage, effectiveFromUtc, effectiveToUtc));
    }

    public bool IsEffective(DateTimeOffset asOfUtc) =>
        asOfUtc >= EffectiveFromUtc && (EffectiveToUtc is null || asOfUtc < EffectiveToUtc);
}
