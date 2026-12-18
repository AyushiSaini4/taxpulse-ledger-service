using System.Text.Json;
using TaxPulse.Application.Abstractions;
using TaxPulse.Domain.Common;
using TaxPulse.Infrastructure.Persistence;

namespace TaxPulse.Infrastructure.Outbox;

/// <summary>
/// Direct-enqueue path for domain events not raised through an AggregateRoot
/// (e.g. a process-manager/saga step). The common case — events raised by
/// Invoice/LedgerEntry during Post() — is handled automatically by
/// AuditSaveChangesInterceptor and does not go through this class; both
/// paths write to the same outbox_messages table inside the same
/// SaveChanges transaction.
/// </summary>
public sealed class EfOutboxWriter : IOutboxWriter
{
    private readonly TaxPulseDbContext _dbContext;

    public EfOutboxWriter(TaxPulseDbContext dbContext) => _dbContext = dbContext;

    public void Enqueue(IDomainEvent domainEvent)
    {
        _dbContext.OutboxMessages.Add(new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = domainEvent.GetType().AssemblyQualifiedName ?? domainEvent.GetType().Name,
            PayloadJson = JsonSerializer.Serialize(domainEvent, domainEvent.GetType()),
            OccurredOnUtc = domainEvent.OccurredOnUtc,
            ProcessedAtUtc = null,
            RetryCount = 0
        });
    }
}
