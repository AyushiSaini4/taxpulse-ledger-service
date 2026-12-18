using TaxPulse.Domain.Common;

namespace TaxPulse.Domain.ValueObjects;

/// <summary>
/// Immutable monetary value stored as minor units (cents/paise) to avoid
/// floating-point drift across repeated tax calculations. All arithmetic
/// enforces same-currency operands.
/// </summary>
public sealed class Money : ValueObject
{
    public long MinorUnits { get; }
    public string CurrencyCode { get; }

    private Money(long minorUnits, string currencyCode)
    {
        MinorUnits = minorUnits;
        CurrencyCode = currencyCode;
    }

    public static Money Zero(string currencyCode) => new(0, Normalize(currencyCode));

    public static Result<Money> FromMinorUnits(long minorUnits, string currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
            return Result.Failure<Money>(Error.Validation("Money.InvalidCurrency", "Currency code must be a 3-letter ISO 4217 code."));

        return Result.Success(new Money(minorUnits, Normalize(currencyCode)));
    }

    public static Result<Money> FromDecimal(decimal amount, string currencyCode, int decimalPlaces = 2)
    {
        if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
            return Result.Failure<Money>(Error.Validation("Money.InvalidCurrency", "Currency code must be a 3-letter ISO 4217 code."));

        var factor = (long)Math.Pow(10, decimalPlaces);
        var minorUnits = (long)Math.Round(amount * factor, MidpointRounding.ToEven);
        return Result.Success(new Money(minorUnits, Normalize(currencyCode)));
    }

    private static string Normalize(string currencyCode) => currencyCode.Trim().ToUpperInvariant();

    public decimal ToDecimal(int decimalPlaces = 2) => MinorUnits / (decimal)Math.Pow(10, decimalPlaces);

    public Result<Money> Add(Money other)
    {
        if (other.CurrencyCode != CurrencyCode)
            return Result.Failure<Money>(Error.Validation("Money.CurrencyMismatch", $"Cannot add {other.CurrencyCode} to {CurrencyCode}."));
        return Result.Success(new Money(MinorUnits + other.MinorUnits, CurrencyCode));
    }

    public Result<Money> Subtract(Money other)
    {
        if (other.CurrencyCode != CurrencyCode)
            return Result.Failure<Money>(Error.Validation("Money.CurrencyMismatch", $"Cannot subtract {other.CurrencyCode} from {CurrencyCode}."));
        return Result.Success(new Money(MinorUnits - other.MinorUnits, CurrencyCode));
    }

    public Money Negate() => new(-MinorUnits, CurrencyCode);

    public bool IsNegative => MinorUnits < 0;

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return MinorUnits;
        yield return CurrencyCode;
    }

    public override string ToString() => $"{ToDecimal():N2} {CurrencyCode}";
}
