using Microsoft.EntityFrameworkCore;
using TaxPulse.Application.Abstractions;
using TaxPulse.Application.Invoices.Dtos;

namespace TaxPulse.Infrastructure.Persistence.Repositories;

/// <summary>
/// Projects ledger_entries directly to DTOs via EF's Select-to-SQL translation
/// (no tracking, no aggregate rehydration) — this is the read side of the
/// CQRS split: query performance is independent of how the write-side
/// aggregate is shaped.
/// </summary>
public sealed class LedgerReadStore : ILedgerReadStore
{
    private readonly TaxPulseDbContext _dbContext;

    public LedgerReadStore(TaxPulseDbContext dbContext) => _dbContext = dbContext;

    public async Task<IReadOnlyList<LedgerEntryDto>> GetByInvoiceIdAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.LedgerEntries
            .AsNoTracking()
            .Where(e => e.InvoiceId == invoiceId)
            .OrderBy(e => e.PostedAtUtc)
            .Select(e => new LedgerEntryRow(
                e.Id, e.InvoiceId, e.EntryType, e.Amount.MinorUnits, e.Amount.CurrencyCode,
                e.GlCode, e.Status, e.ReversalOfEntryId, e.PostedAtUtc))
            .ToListAsync(cancellationToken);

        return rows.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<LedgerEntryDto>> GetByDateRangeAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.LedgerEntries
            .AsNoTracking()
            .Where(e => e.PostedAtUtc >= fromUtc && e.PostedAtUtc < toUtc)
            .OrderBy(e => e.PostedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new LedgerEntryRow(
                e.Id, e.InvoiceId, e.EntryType, e.Amount.MinorUnits, e.Amount.CurrencyCode,
                e.GlCode, e.Status, e.ReversalOfEntryId, e.PostedAtUtc))
            .ToListAsync(cancellationToken);

        return rows.Select(ToDto).ToList();
    }

    // Owned-type members (Money.MinorUnits/CurrencyCode) are plain mapped
    // columns and translate to SQL fine; the decimal conversion (division by
    // 100) is a client-side computation, so it happens after materialization
    // rather than inside the EF Select expression.
    private static LedgerEntryDto ToDto(LedgerEntryRow row) => new(
        row.Id,
        row.InvoiceId,
        row.EntryType.ToString(),
        row.AmountMinorUnits / 100m,
        row.CurrencyCode,
        row.GlCode,
        row.Status.ToString(),
        row.ReversalOfEntryId,
        row.PostedAtUtc);

    private sealed record LedgerEntryRow(
        Guid Id,
        Guid InvoiceId,
        Domain.Enums.LedgerEntryType EntryType,
        long AmountMinorUnits,
        string CurrencyCode,
        string GlCode,
        Domain.Enums.LedgerEntryStatus Status,
        Guid? ReversalOfEntryId,
        DateTimeOffset PostedAtUtc);
}
