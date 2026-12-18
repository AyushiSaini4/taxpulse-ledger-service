using TaxPulse.Domain.Common;

namespace TaxPulse.Application.Abstractions;

/// <summary>
/// Writes a domain event to the transactional outbox table. Called by the
/// SaveChanges interceptor inside the same DB transaction as the aggregate
/// mutation — never called directly by command handlers.
/// </summary>
public interface IOutboxWriter
{
    void Enqueue(IDomainEvent domainEvent);
}
