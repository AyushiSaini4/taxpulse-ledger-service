namespace TaxPulse.Application.Invoices.Dtos;

public sealed record PostInvoiceRequest(
    string CustomerReference,
    string JurisdictionCode,
    string CurrencyCode,
    string IdempotencyKey,
    IReadOnlyList<InvoiceLineRequest> Lines);
