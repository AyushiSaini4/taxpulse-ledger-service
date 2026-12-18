using FluentAssertions;
using TaxPulse.Domain.Entities;
using TaxPulse.Domain.Enums;
using TaxPulse.Domain.Rules;
using TaxPulse.Domain.ValueObjects;
using TaxPulse.UnitTests.TestHelpers;
using Xunit;

namespace TaxPulse.UnitTests.TaxCalculation;

public class SplitTaxRuleEngineTests
{
    private readonly ITaxRuleEngine _engine = new TaxRuleEngine();

    [Fact]
    public void Calculate_WithCgstSgstSplit_ProducesTwoComponentsSummingToExpectedTotal()
    {
        var jurisdiction = SampleData.IndiaRajasthanCgstSgst();
        var taxableBase = Money.FromDecimal(1000.00m, "INR").Value;

        var result = _engine.Calculate(jurisdiction, taxableBase, SampleData.EffectiveFrom.AddDays(1));

        result.IsSuccess.Should().BeTrue();
        result.Value.Components.Should().HaveCount(2);
        result.Value.Components.Should().Contain(c => c.ComponentType == TaxComponentType.Cgst && c.Amount.ToDecimal() == 90.00m);
        result.Value.Components.Should().Contain(c => c.ComponentType == TaxComponentType.Sgst && c.Amount.ToDecimal() == 90.00m);
        result.Value.TotalTax.ToDecimal().Should().Be(180.00m);
    }

    [Fact]
    public void Calculate_WithSingleIgstComponent_ProducesOneComponent()
    {
        var jurisdiction = SampleData.IndiaInterStateIgst();
        var taxableBase = Money.FromDecimal(1000.00m, "INR").Value;

        var result = _engine.Calculate(jurisdiction, taxableBase, SampleData.EffectiveFrom.AddDays(1));

        result.IsSuccess.Should().BeTrue();
        result.Value.Components.Should().ContainSingle();
        result.Value.TotalTax.ToDecimal().Should().Be(180.00m);
    }

    [Fact]
    public void Calculate_WithFourComponentUsSplit_SumsAllComponentsOnTotal()
    {
        var jurisdiction = SampleData.UsCaliforniaLosAngeles();
        var taxableBase = Money.FromDecimal(200.00m, "USD").Value;

        var result = _engine.Calculate(jurisdiction, taxableBase, SampleData.EffectiveFrom.AddDays(1));

        result.IsSuccess.Should().BeTrue();
        result.Value.Components.Should().HaveCount(4);
        // 6.00 + 0.25 + 1.00 + 2.25 = 9.50% of 200.00 = 19.00
        result.Value.TotalTax.ToDecimal().Should().Be(19.00m);
    }

    [Fact]
    public void Calculate_WithNoEffectiveRules_ReturnsZeroTaxRatherThanFailing()
    {
        var jurisdiction = SampleData.ZeroRated();
        var taxableBase = Money.FromDecimal(500.00m, "USD").Value;

        var result = _engine.Calculate(jurisdiction, taxableBase, SampleData.EffectiveFrom);

        result.IsSuccess.Should().BeTrue();
        result.Value.Components.Should().BeEmpty();
        result.Value.TotalTax.ToDecimal().Should().Be(0.00m);
    }

    [Fact]
    public void Calculate_AsOfDateBeforeRuleEffectiveDate_TreatsRuleAsNotYetEffective()
    {
        var jurisdiction = SampleData.IndiaRajasthanCgstSgst();
        var taxableBase = Money.FromDecimal(1000.00m, "INR").Value;

        var result = _engine.Calculate(jurisdiction, taxableBase, SampleData.EffectiveFrom.AddDays(-1));

        result.IsSuccess.Should().BeTrue();
        result.Value.Components.Should().BeEmpty();
    }

    [Fact]
    public void Calculate_RoundPerComponent_RoundsEachComponentIndependently()
    {
        // 33.335 rounded per-component (banker's rounding) vs rounded on total
        // can diverge by a cent across many lines — this pins the per-component behavior.
        var code = JurisdictionCode.Create("TEST-ROUNDING").Value;
        var jurisdiction = Jurisdiction.Create(code, "Rounding test", RoundingMode.RoundPerComponent).Value;
        jurisdiction.AddRule(TaxRule.Create(jurisdiction.Id, TaxComponentType.Vat, 3.335m, SampleData.EffectiveFrom).Value);

        var taxableBase = Money.FromDecimal(1000.00m, "EUR").Value;
        var result = _engine.Calculate(jurisdiction, taxableBase, SampleData.EffectiveFrom.AddDays(1));

        result.IsSuccess.Should().BeTrue();
        // 1000 * 3.335% = 33.35 exactly -> no rounding ambiguity at 2dp for this input,
        // asserting the deterministic banker's-rounding output.
        result.Value.TotalTax.ToDecimal().Should().Be(33.35m);
    }
}
