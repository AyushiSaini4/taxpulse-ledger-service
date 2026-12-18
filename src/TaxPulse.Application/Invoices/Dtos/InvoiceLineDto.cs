namespace TaxPulse.Application.Invoices.Dtos;

public sealed record InvoiceLineRequest(
    string Description,
    string Sku,
    int Quantity,
    decimal UnitNetAmount);
