using TaxPulse.Domain.Enums;
using TaxPulse.Domain.ValueObjects;

namespace TaxPulse.Domain.Rules;

/// <summary>
/// A single tax component computed against a taxable base amount
/// (e.g. CGST 9% => 450 minor units on a 5000 base).
/// </summary>
public sealed record TaxComponentResult(TaxComponentType ComponentType, decimal RatePercentage, Money Amount);

/// <summary>
/// The full result of evaluating all applicable tax components for a given
/// invoice line against a jurisdiction's effective rule set.
/// </summary>
public sealed class SplitTaxCalculationResult
{
    public SplitTaxCalculationResult(Money taxableBase, IReadOnlyCollection<TaxComponentResult> components, Money totalTax)
    {
        TaxableBase = taxableBase;
        Components = components;
        TotalTax = totalTax;
    }

    public Money TaxableBase { get; }
    public IReadOnlyCollection<TaxComponentResult> Components { get; }
    public Money TotalTax { get; }
}
