using TaxPulse.Application.Invoices.Dtos;

namespace TaxPulse.Application.Abstractions;

/// <summary>
/// Read-only projection over posted ledger entries, used for the audit-trail
/// export endpoint. Kept separate from IInvoiceRepository so the query side
/// can be backed by a dedicated read replica/projection without touching the
/// write-side aggregate repository.
/// </summary>
public interface ILedgerReadStore
{
    Task<IReadOnlyList<LedgerEntryDto>> GetByInvoiceIdAsync(Guid invoiceId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LedgerEntryDto>> GetByDateRangeAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
