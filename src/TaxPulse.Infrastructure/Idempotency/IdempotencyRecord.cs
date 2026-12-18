namespace TaxPulse.Infrastructure.Idempotency;

/// <summary>
/// Persisted idempotency reservation/result. Uniqueness on (Key, Scope) is
/// enforced via a unique index in the EF configuration — the database, not
/// application code, is the source of truth for "has this key been used".
/// </summary>
public sealed class IdempotencyRecord
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public DateTimeOffset ReservedAtUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public string? ResponseBodyJson { get; set; }
}
