using TaxPulse.Domain.Common;

namespace TaxPulse.Domain.Events;

public sealed record InvoicePostedDomainEvent(
    Guid EventId,
    DateTimeOffset OccurredOnUtc,
    Guid InvoiceId,
    string IdempotencyKey,
    long TotalMinorUnits,
    string CurrencyCode) : IDomainEvent
{
    public static InvoicePostedDomainEvent Create(Guid invoiceId, string idempotencyKey, long totalMinorUnits, string currencyCode) =>
        new(Guid.NewGuid(), DateTimeOffset.UtcNow, invoiceId, idempotencyKey, totalMinorUnits, currencyCode);
}
