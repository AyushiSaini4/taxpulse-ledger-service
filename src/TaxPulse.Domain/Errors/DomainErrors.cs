using TaxPulse.Domain.Common;

namespace TaxPulse.Domain.Errors;

/// <summary>Centralized catalog of well-known domain errors, keyed by stable codes
/// so the Api layer can map them to ProblemDetails `type` URIs deterministically.</summary>
public static class DomainErrors
{
    public static class Invoice
    {
        public static Error AlreadyPosted(Guid invoiceId) =>
            Error.Conflict("Invoice.AlreadyPosted", $"Invoice {invoiceId} has already been posted and cannot be modified.");

        public static Error NoLines() =>
            Error.Validation("Invoice.NoLines", "An invoice must contain at least one line item.");

        public static Error NotFound(Guid invoiceId) =>
            Error.NotFound("Invoice.NotFound", $"Invoice {invoiceId} was not found.");

        public static Error JurisdictionNotFound(string code) =>
            Error.NotFound("Invoice.JurisdictionNotFound", $"No jurisdiction configured for code '{code}'.");
    }

    public static class Ledger
    {
        public static Error DuplicateIdempotencyKey(string key) =>
            Error.Conflict("Ledger.DuplicateIdempotencyKey", $"A posting already exists for idempotency key '{key}'.");

        public static Error EntryAlreadyReversed(Guid ledgerEntryId) =>
            Error.Conflict("Ledger.EntryAlreadyReversed", $"Ledger entry {ledgerEntryId} has already been reversed.");
    }
}
