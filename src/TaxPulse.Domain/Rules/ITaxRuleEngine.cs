using TaxPulse.Domain.Common;
using TaxPulse.Domain.Entities;
using TaxPulse.Domain.ValueObjects;

namespace TaxPulse.Domain.Rules;

/// <summary>
/// Evaluates a jurisdiction's effective tax rules against a taxable base
/// amount, producing a split-component breakdown (e.g. CGST + SGST, or
/// State + County + City + Special) honoring the jurisdiction's rounding mode.
/// </summary>
public interface ITaxRuleEngine
{
    Result<SplitTaxCalculationResult> Calculate(Jurisdiction jurisdiction, Money taxableBase, DateTimeOffset asOfUtc);
}
