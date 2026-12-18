using TaxPulse.Domain.Common;
using TaxPulse.Domain.Enums;
using TaxPulse.Domain.Events;
using TaxPulse.Domain.ValueObjects;

namespace TaxPulse.Domain.Entities;

/// <summary>
/// An immutable posted ledger line. Once created, an entry's amount, type and
/// invoice linkage never change; a correction is modelled as a new, opposite
/// Adjustment entry linked back via ReversalOfEntryId — never an in-place edit.
/// This is what makes the ledger audit-trail-safe.
/// </summary>
public sealed class LedgerEntry : AggregateRoot
{
    private LedgerEntry() { } // EF Core

    private LedgerEntry(
        Guid id,
        Guid invoiceId,
        LedgerEntryType entryType,
        Money amount,
        string glCode,
        Guid? reversalOfEntryId)
        : base(id)
    {
        InvoiceId = invoiceId;
        EntryType = entryType;
        Amount = amount;
        GlCode = glCode;
        Status = LedgerEntryStatus.Posted;
        ReversalOfEntryId = reversalOfEntryId;
        PostedAtUtc = DateTimeOffset.UtcNow;
    }

    public Guid InvoiceId { get; private set; }
    public LedgerEntryType EntryType { get; private set; }
    public Money Amount { get; private set; } = null!;
    public string GlCode { get; private set; } = string.Empty;
    public LedgerEntryStatus Status { get; private set; }
    public Guid? ReversalOfEntryId { get; private set; }
    public DateTimeOffset PostedAtUtc { get; private set; }

    public static Result<LedgerEntry> Create(Guid invoiceId, LedgerEntryType entryType, Money amount, string glCode)
    {
        if (string.IsNullOrWhiteSpace(glCode))
            return Result.Failure<LedgerEntry>(Error.Validation("LedgerEntry.GlCodeRequired", "A GL code is required for every ledger entry."));

        var entry = new LedgerEntry(Guid.NewGuid(), invoiceId, entryType, amount, glCode.Trim(), reversalOfEntryId: null);
        entry.Raise(LedgerEntryCreatedDomainEvent.Create(entry.Id, invoiceId, entryType, amount.MinorUnits, amount.CurrencyCode));
        return Result.Success(entry);
    }

    /// <summary>Creates the opposite-signed Adjustment entry that reverses this one,
    /// and marks this entry Reversed. Both entries persist — history is never deleted.</summary>
    public Result<LedgerEntry> Reverse(string glCode)
    {
        if (Status == LedgerEntryStatus.Reversed)
            return Result.Failure<LedgerEntry>(Errors.DomainErrors.Ledger.EntryAlreadyReversed(Id));

        var reversal = new LedgerEntry(Guid.NewGuid(), InvoiceId, LedgerEntryType.Adjustment, Amount.Negate(), glCode, Id);
        reversal.Raise(LedgerEntryCreatedDomainEvent.Create(reversal.Id, InvoiceId, reversal.EntryType, reversal.Amount.MinorUnits, reversal.Amount.CurrencyCode));

        Status = LedgerEntryStatus.Reversed;
        return Result.Success(reversal);
    }
}
