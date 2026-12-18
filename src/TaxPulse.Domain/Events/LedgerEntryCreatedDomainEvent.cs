using TaxPulse.Domain.Common;
using TaxPulse.Domain.Enums;

namespace TaxPulse.Domain.Events;

public sealed record LedgerEntryCreatedDomainEvent(
    Guid EventId,
    DateTimeOffset OccurredOnUtc,
    Guid LedgerEntryId,
    Guid InvoiceId,
    LedgerEntryType EntryType,
    long AmountMinorUnits,
    string CurrencyCode) : IDomainEvent
{
    public static LedgerEntryCreatedDomainEvent Create(Guid ledgerEntryId, Guid invoiceId, LedgerEntryType entryType, long amountMinorUnits, string currencyCode) =>
        new(Guid.NewGuid(), DateTimeOffset.UtcNow, ledgerEntryId, invoiceId, entryType, amountMinorUnits, currencyCode);
}
