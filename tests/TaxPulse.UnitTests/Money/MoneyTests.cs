using FluentAssertions;
using TaxPulse.Domain.ValueObjects;
using Xunit;

namespace TaxPulse.UnitTests.Money;

public class MoneyTests
{
    [Theory]
    [InlineData(10.00, "usd", 1000)]
    [InlineData(0.01, "USD", 1)]
    [InlineData(99.995, "USD", 1000)] // midpoint rounds to even
    public void FromDecimal_ConvertsToMinorUnitsAndNormalizesCurrency(decimal amount, string currency, long expectedMinorUnits)
    {
        var result = TaxPulse.Domain.ValueObjects.Money.FromDecimal(amount, currency);

        result.IsSuccess.Should().BeTrue();
        result.Value.MinorUnits.Should().Be(expectedMinorUnits);
        result.Value.CurrencyCode.Should().Be(currency.Trim().ToUpperInvariant());
    }

    [Fact]
    public void FromDecimal_WithInvalidCurrencyCode_Fails()
    {
        var result = TaxPulse.Domain.ValueObjects.Money.FromDecimal(10m, "US");

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Money.InvalidCurrency");
    }

    [Fact]
    public void Add_WithSameCurrency_SumsMinorUnits()
    {
        var a = TaxPulse.Domain.ValueObjects.Money.FromDecimal(10.00m, "USD").Value;
        var b = TaxPulse.Domain.ValueObjects.Money.FromDecimal(5.50m, "USD").Value;

        var result = a.Add(b);

        result.IsSuccess.Should().BeTrue();
        result.Value.ToDecimal().Should().Be(15.50m);
    }

    [Fact]
    public void Add_WithDifferentCurrency_FailsWithCurrencyMismatch()
    {
        var usd = TaxPulse.Domain.ValueObjects.Money.FromDecimal(10.00m, "USD").Value;
        var eur = TaxPulse.Domain.ValueObjects.Money.FromDecimal(10.00m, "EUR").Value;

        var result = usd.Add(eur);

        result.IsFailure.Should().BeTrue();
        result.Error.Code.Should().Be("Money.CurrencyMismatch");
    }

    [Fact]
    public void TwoMoneyInstances_WithSameValueAndCurrency_AreEqual()
    {
        var a = TaxPulse.Domain.ValueObjects.Money.FromDecimal(42.00m, "GBP").Value;
        var b = TaxPulse.Domain.ValueObjects.Money.FromDecimal(42.00m, "GBP").Value;

        a.Should().Be(b);
        (a == b).Should().BeTrue();
    }

    [Fact]
    public void Negate_FlipsSignButKeepsCurrency()
    {
        var money = TaxPulse.Domain.ValueObjects.Money.FromDecimal(25.00m, "USD").Value;

        var negated = money.Negate();

        negated.ToDecimal().Should().Be(-25.00m);
        negated.CurrencyCode.Should().Be("USD");
    }
}
