using TaxPulse.Domain.Common;

namespace TaxPulse.Domain.ValueObjects;

/// <summary>
/// Composite identifier for a tax jurisdiction, e.g. "IN-RJ" (India, Rajasthan)
/// or "US-CA-LOSANGELES". Country-only codes are also valid (e.g. "DE" for a
/// single-rate EU VAT jurisdiction).
/// </summary>
public sealed class JurisdictionCode : ValueObject
{
    public string Value { get; }

    private JurisdictionCode(string value) => Value = value;

    public static Result<JurisdictionCode> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<JurisdictionCode>(Error.Validation("Jurisdiction.Empty", "Jurisdiction code cannot be empty."));

        var normalized = value.Trim().ToUpperInvariant();

        if (normalized.Length > 32)
            return Result.Failure<JurisdictionCode>(Error.Validation("Jurisdiction.TooLong", "Jurisdiction code must be 32 characters or fewer."));

        return Result.Success(new JurisdictionCode(normalized));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
