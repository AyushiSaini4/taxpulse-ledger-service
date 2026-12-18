namespace TaxPulse.Application.Invoices.Dtos;

public sealed record LedgerEntryDto(
    Guid LedgerEntryId,
    Guid InvoiceId,
    string EntryType,
    decimal Amount,
    string CurrencyCode,
    string GlCode,
    string Status,
    Guid? ReversalOfEntryId,
    DateTimeOffset PostedAtUtc);
