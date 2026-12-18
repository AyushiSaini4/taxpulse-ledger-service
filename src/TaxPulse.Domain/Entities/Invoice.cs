using TaxPulse.Domain.Common;
using TaxPulse.Domain.Enums;
using TaxPulse.Domain.Errors;
using TaxPulse.Domain.Events;
using TaxPulse.Domain.Rules;
using TaxPulse.Domain.ValueObjects;

namespace TaxPulse.Domain.Entities;

public enum InvoiceStatus
{
    Draft = 0,
    Posted = 1
}

/// <summary>
/// Aggregate root for an invoice. Owns its lines and is the single consistency
/// boundary that posts the invoice to the ledger: Post() is the only way
/// ledger entries get created, so every posting is derived from a frozen,
/// internally-consistent snapshot of lines + jurisdiction + tax rules.
/// </summary>
public sealed class Invoice : AggregateRoot
{
    private readonly List<InvoiceLine> _lines = new();
    private readonly List<LedgerEntry> _ledgerEntries = new();

    private Invoice() { } // EF Core

    private Invoice(Guid id, string customerReference, JurisdictionCode jurisdictionCode, string currencyCode, IdempotencyKey idempotencyKey)
        : base(id)
    {
        CustomerReference = customerReference;
        JurisdictionCode = jurisdictionCode;
        CurrencyCode = currencyCode;
        IdempotencyKey = idempotencyKey;
        Status = InvoiceStatus.Draft;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public string CustomerReference { get; private set; } = string.Empty;
    public JurisdictionCode JurisdictionCode { get; private set; } = null!;
    public string CurrencyCode { get; private set; } = string.Empty;
    public IdempotencyKey IdempotencyKey { get; private set; } = null!;
    public InvoiceStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? PostedAtUtc { get; private set; }
    public Money TaxableTotal { get; private set; } = null!;
    public Money TaxTotal { get; private set; } = null!;
    public Money GrandTotal { get; private set; } = null!;

    public IReadOnlyCollection<InvoiceLine> Lines => _lines.AsReadOnly();
    public IReadOnlyCollection<LedgerEntry> LedgerEntries => _ledgerEntries.AsReadOnly();

    public static Result<Invoice> Create(
        string customerReference,
        JurisdictionCode jurisdictionCode,
        string currencyCode,
        IdempotencyKey idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(customerReference))
            return Result.Failure<Invoice>(Error.Validation("Invoice.CustomerReferenceRequired", "Customer reference is required."));

        var invoice = new Invoice(Guid.NewGuid(), customerReference.Trim(), jurisdictionCode, currencyCode, idempotencyKey);
        invoice.TaxableTotal = Money.Zero(currencyCode);
        invoice.TaxTotal = Money.Zero(currencyCode);
        invoice.GrandTotal = Money.Zero(currencyCode);
        return Result.Success(invoice);
    }

    public Result AddLine(InvoiceLine line)
    {
        if (Status != InvoiceStatus.Draft)
            return Result.Failure(DomainErrors.Invoice.AlreadyPosted(Id));

        _lines.Add(line);
        return Result.Success();
    }

    /// <summary>
    /// Computes split tax per line against the jurisdiction's effective rules,
    /// freezes the invoice totals, raises an InvoicePostedDomainEvent, and
    /// generates the balancing ledger entries (debit = taxable + tax,
    /// credit = revenue + tax payable). This is the single write path into
    /// the ledger — posting is idempotent at the Application layer via
    /// IdempotencyKey, so Post() itself assumes it is only ever called once
    /// per invoice instance.
    /// </summary>
    public Result Post(Jurisdiction jurisdiction, ITaxRuleEngine taxRuleEngine, DateTimeOffset asOfUtc, string revenueGlCode, string taxPayableGlCode)
    {
        if (Status != InvoiceStatus.Draft)
            return Result.Failure(DomainErrors.Invoice.AlreadyPosted(Id));

        if (_lines.Count == 0)
            return Result.Failure(DomainErrors.Invoice.NoLines());

        var taxableTotal = Money.Zero(CurrencyCode);
        var taxTotal = Money.Zero(CurrencyCode);

        foreach (var line in _lines)
        {
            var lineTaxableResult = Money.FromDecimal(line.NetAmount.ToDecimal() * line.Quantity, CurrencyCode);
            if (lineTaxableResult.IsFailure) return Result.Failure(lineTaxableResult.Error);

            var calcResult = taxRuleEngine.Calculate(jurisdiction, lineTaxableResult.Value, asOfUtc);
            if (calcResult.IsFailure) return Result.Failure(calcResult.Error);

            var taxableAddResult = taxableTotal.Add(lineTaxableResult.Value);
            if (taxableAddResult.IsFailure) return Result.Failure(taxableAddResult.Error);
            taxableTotal = taxableAddResult.Value;

            var taxAddResult = taxTotal.Add(calcResult.Value.TotalTax);
            if (taxAddResult.IsFailure) return Result.Failure(taxAddResult.Error);
            taxTotal = taxAddResult.Value;
        }

        var grandTotalResult = taxableTotal.Add(taxTotal);
        if (grandTotalResult.IsFailure) return Result.Failure(grandTotalResult.Error);

        TaxableTotal = taxableTotal;
        TaxTotal = taxTotal;
        GrandTotal = grandTotalResult.Value;
        Status = InvoiceStatus.Posted;
        PostedAtUtc = asOfUtc;

        // Balancing double-entry postings: a Debit for the gross receivable,
        // and two Credits (revenue net of tax, and tax payable) that sum to it.
        var debitResult = LedgerEntry.Create(Id, LedgerEntryType.Debit, GrandTotal, revenueGlCode);
        if (debitResult.IsFailure) return Result.Failure(debitResult.Error);

        var revenueCreditResult = LedgerEntry.Create(Id, LedgerEntryType.Credit, TaxableTotal, revenueGlCode);
        if (revenueCreditResult.IsFailure) return Result.Failure(revenueCreditResult.Error);

        var taxCreditResult = LedgerEntry.Create(Id, LedgerEntryType.Credit, TaxTotal, taxPayableGlCode);
        if (taxCreditResult.IsFailure) return Result.Failure(taxCreditResult.Error);

        _ledgerEntries.Add(debitResult.Value);
        _ledgerEntries.Add(revenueCreditResult.Value);
        _ledgerEntries.Add(taxCreditResult.Value);

        foreach (var entry in new[] { debitResult.Value, revenueCreditResult.Value, taxCreditResult.Value })
        foreach (var domainEvent in entry.DomainEvents)
            Raise(domainEvent);

        Raise(InvoicePostedDomainEvent.Create(Id, IdempotencyKey.Value, GrandTotal.MinorUnits, CurrencyCode));

        return Result.Success();
    }
}
