using TaxPulse.Domain.Common;
using TaxPulse.Domain.ValueObjects;

namespace TaxPulse.Domain.Entities;

/// <summary>
/// A single taxable line item on an invoice. The net amount is the taxable
/// base; tax is computed per-line by the TaxRuleEngine against the invoice's
/// jurisdiction so mixed-rate baskets (e.g. a cart with both standard-rated
/// and zero-rated items) are handled correctly.
/// </summary>
public sealed class InvoiceLine : Entity
{
    private InvoiceLine() { } // EF Core

    private InvoiceLine(Guid id, Guid invoiceId, string description, Money netAmount, int quantity, string sku)
        : base(id)
    {
        InvoiceId = invoiceId;
        Description = description;
        NetAmount = netAmount;
        Quantity = quantity;
        Sku = sku;
    }

    public Guid InvoiceId { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public Money NetAmount { get; private set; } = null!;
    public int Quantity { get; private set; }
    public string Sku { get; private set; } = string.Empty;

    public static Result<InvoiceLine> Create(Guid invoiceId, string description, Money netAmount, int quantity, string sku)
    {
        if (string.IsNullOrWhiteSpace(description))
            return Result.Failure<InvoiceLine>(Error.Validation("InvoiceLine.DescriptionRequired", "Line description is required."));

        if (quantity <= 0)
            return Result.Failure<InvoiceLine>(Error.Validation("InvoiceLine.InvalidQuantity", "Quantity must be greater than zero."));

        if (netAmount.IsNegative)
            return Result.Failure<InvoiceLine>(Error.Validation("InvoiceLine.NegativeAmount", "Line net amount cannot be negative."));

        return Result.Success(new InvoiceLine(Guid.NewGuid(), invoiceId, description.Trim(), netAmount, quantity, sku.Trim()));
    }
}
