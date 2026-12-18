using TaxPulse.Domain.Common;

namespace TaxPulse.Domain.ValueObjects;

/// <summary>
/// Client-supplied key (typically an Idempotency-Key header) that de-duplicates
/// invoice postings. Scoped per-endpoint by the caller; uniqueness is enforced
/// at the database layer via a unique index on (Key, Scope).
/// </summary>
public sealed class IdempotencyKey : ValueObject
{
    public string Value { get; }

    private IdempotencyKey(string value) => Value = value;

    public static Result<IdempotencyKey> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<IdempotencyKey>(Error.Validation("IdempotencyKey.Empty", "Idempotency key cannot be empty."));

        if (value.Length is < 8 or > 128)
            return Result.Failure<IdempotencyKey>(Error.Validation("IdempotencyKey.InvalidLength", "Idempotency key must be between 8 and 128 characters."));

        return Result.Success(new IdempotencyKey(value.Trim()));
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
