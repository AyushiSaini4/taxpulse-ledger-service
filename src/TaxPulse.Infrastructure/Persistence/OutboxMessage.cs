namespace TaxPulse.Infrastructure.Persistence;

/// <summary>
/// Transactional outbox row. Written in the same DB transaction as the
/// aggregate change that raised the domain event (see
/// Interceptors/AuditSaveChangesInterceptor). A background dispatcher polls
/// rows where ProcessedAtUtc IS NULL, publishes them via IMessageBus, and
/// stamps ProcessedAtUtc — giving at-least-once delivery without a
/// distributed transaction. See docs/adr-001-outbox-idempotency.md.
/// </summary>
public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = string.Empty;
    public DateTimeOffset OccurredOnUtc { get; set; }
    public DateTimeOffset? ProcessedAtUtc { get; set; }
    public string? Error { get; set; }
    public int RetryCount { get; set; }
}
