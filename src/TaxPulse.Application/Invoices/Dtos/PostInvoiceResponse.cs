namespace TaxPulse.Application.Invoices.Dtos;

public sealed record PostInvoiceResponse(
    Guid InvoiceId,
    string Status,
    decimal TaxableTotal,
    decimal TaxTotal,
    decimal GrandTotal,
    string CurrencyCode,
    DateTimeOffset? PostedAtUtc,
    bool WasReplayedFromIdempotencyKey);
