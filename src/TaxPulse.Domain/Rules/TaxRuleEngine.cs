using TaxPulse.Domain.Common;
using TaxPulse.Domain.Entities;
using TaxPulse.Domain.Enums;
using TaxPulse.Domain.ValueObjects;

namespace TaxPulse.Domain.Rules;

/// <summary>
/// Default split-rate tax engine. Stateless and deterministic: given the same
/// jurisdiction snapshot, base amount and as-of date it always produces the
/// same result, which is what makes ledger postings replayable/idempotent.
/// </summary>
public sealed class TaxRuleEngine : ITaxRuleEngine
{
    public Result<SplitTaxCalculationResult> Calculate(Jurisdiction jurisdiction, Money taxableBase, DateTimeOffset asOfUtc)
    {
        var effectiveRules = jurisdiction.GetEffectiveRules(asOfUtc).ToList();

        if (effectiveRules.Count == 0)
        {
            // No effective rule = legitimately zero-rated/out-of-scope, not an error.
            return Result.Success(new SplitTaxCalculationResult(taxableBase, Array.Empty<TaxComponentResult>(), Money.Zero(taxableBase.CurrencyCode)));
        }

        var components = new List<TaxComponentResult>();
        var runningTotal = Money.Zero(taxableBase.CurrencyCode);

        foreach (var rule in effectiveRules.OrderBy(r => r.ComponentType))
        {
            var rawAmount = taxableBase.ToDecimal() * (rule.RatePercentage / 100m);
            var roundedAmount = ApplyRounding(rawAmount, jurisdiction.RoundingMode);

            var componentMoneyResult = Money.FromDecimal(roundedAmount, taxableBase.CurrencyCode);
            if (componentMoneyResult.IsFailure)
                return Result.Failure<SplitTaxCalculationResult>(componentMoneyResult.Error);

            components.Add(new TaxComponentResult(rule.ComponentType, rule.RatePercentage, componentMoneyResult.Value));

            var addResult = runningTotal.Add(componentMoneyResult.Value);
            if (addResult.IsFailure)
                return Result.Failure<SplitTaxCalculationResult>(addResult.Error);

            runningTotal = addResult.Value;
        }

        if (jurisdiction.RoundingMode == RoundingMode.RoundOnTotal)
        {
            // Components above were computed unrounded in this branch's intent;
            // re-derive the total as a single rounding pass over the raw sum.
            var rawTotal = effectiveRules.Sum(r => taxableBase.ToDecimal() * (r.RatePercentage / 100m));
            var roundedTotalResult = Money.FromDecimal(Math.Round(rawTotal, 2, MidpointRounding.ToEven), taxableBase.CurrencyCode);
            if (roundedTotalResult.IsFailure)
                return Result.Failure<SplitTaxCalculationResult>(roundedTotalResult.Error);

            runningTotal = roundedTotalResult.Value;
        }

        return Result.Success(new SplitTaxCalculationResult(taxableBase, components, runningTotal));
    }

    private static decimal ApplyRounding(decimal rawAmount, RoundingMode mode) => mode switch
    {
        RoundingMode.RoundUp => Math.Ceiling(rawAmount * 100) / 100,
        RoundingMode.Truncate => Math.Truncate(rawAmount * 100) / 100,
        RoundingMode.RoundOnTotal => rawAmount, // left unrounded; total is rounded once by the caller
        _ => Math.Round(rawAmount, 2, MidpointRounding.ToEven) // RoundPerComponent (default)
    };
}
