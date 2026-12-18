namespace TaxPulse.Domain.Common;

/// <summary>
/// Marker interface for domain events raised by aggregates. The Infrastructure
/// layer's SaveChanges interceptor drains these and writes them to the
/// transactional outbox in the same DB transaction as the aggregate change
/// (the outbox pattern — see docs/adr-001-outbox-idempotency.md).
/// </summary>
public interface IDomainEvent
{
    Guid EventId { get; }
    DateTimeOffset OccurredOnUtc { get; }
}
