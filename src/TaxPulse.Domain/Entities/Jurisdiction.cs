using TaxPulse.Domain.Common;
using TaxPulse.Domain.ValueObjects;

namespace TaxPulse.Domain.Entities;

/// <summary>
/// A taxing authority (country, state/province, or sub-state district) that
/// owns one or more TaxRules effective over non-overlapping date ranges.
/// </summary>
public sealed class Jurisdiction : Entity
{
    private readonly List<TaxRule> _rules = new();

    private Jurisdiction() { } // EF Core

    private Jurisdiction(Guid id, JurisdictionCode code, string displayName, Enums.RoundingMode roundingMode)
        : base(id)
    {
        Code = code;
        DisplayName = displayName;
        RoundingMode = roundingMode;
    }

    public JurisdictionCode Code { get; private set; } = null!;
    public string DisplayName { get; private set; } = string.Empty;
    public Enums.RoundingMode RoundingMode { get; private set; }
    public IReadOnlyCollection<TaxRule> Rules => _rules.AsReadOnly();

    public static Result<Jurisdiction> Create(JurisdictionCode code, string displayName, Enums.RoundingMode roundingMode)
    {
        if (string.IsNullOrWhiteSpace(displayName))
            return Result.Failure<Jurisdiction>(Error.Validation("Jurisdiction.NameRequired", "Jurisdiction display name is required."));

        return Result.Success(new Jurisdiction(Guid.NewGuid(), code, displayName.Trim(), roundingMode));
    }

    public Result AddRule(TaxRule rule)
    {
        var overlapping = _rules.Any(r =>
            r.ComponentType == rule.ComponentType &&
            DateRangesOverlap(r.EffectiveFromUtc, r.EffectiveToUtc, rule.EffectiveFromUtc, rule.EffectiveToUtc));

        if (overlapping)
            return Result.Failure(Error.Conflict("Jurisdiction.OverlappingRule",
                $"A rule for component {rule.ComponentType} already exists with an overlapping effective date range."));

        _rules.Add(rule);
        return Result.Success();
    }

    public IEnumerable<TaxRule> GetEffectiveRules(DateTimeOffset asOfUtc) =>
        _rules.Where(r => r.IsEffective(asOfUtc));

    private static bool DateRangesOverlap(
        DateTimeOffset aFrom, DateTimeOffset? aTo,
        DateTimeOffset bFrom, DateTimeOffset? bTo)
    {
        var aEnd = aTo ?? DateTimeOffset.MaxValue;
        var bEnd = bTo ?? DateTimeOffset.MaxValue;
        return aFrom <= bEnd && bFrom <= aEnd;
    }
}
