using TaxPulse.Application.Abstractions;
using TaxPulse.Application.Abstractions.Messaging;
using TaxPulse.Application.Invoices.Dtos;
using TaxPulse.Domain.Common;

namespace TaxPulse.Application.Invoices.Queries;

public sealed class GetLedgerEntriesQueryHandler : IQueryHandler<GetLedgerEntriesQuery, IReadOnlyList<LedgerEntryDto>>
{
    private readonly ILedgerReadStore _ledgerReadStore;

    public GetLedgerEntriesQueryHandler(ILedgerReadStore ledgerReadStore) => _ledgerReadStore = ledgerReadStore;

    public async Task<Result<IReadOnlyList<LedgerEntryDto>>> Handle(GetLedgerEntriesQuery query, CancellationToken cancellationToken)
    {
        if (query.InvoiceId is { } invoiceId)
        {
            var entries = await _ledgerReadStore.GetByInvoiceIdAsync(invoiceId, cancellationToken);
            return Result.Success(entries);
        }

        var fromUtc = query.FromUtc ?? DateTimeOffset.UtcNow.AddDays(-30);
        var toUtc = query.ToUtc ?? DateTimeOffset.UtcNow;

        if (toUtc <= fromUtc)
            return Result.Failure<IReadOnlyList<LedgerEntryDto>>(
                Error.Validation("LedgerQuery.InvalidRange", "'to' must be after 'from'."));

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 1000 ? 100 : query.PageSize;

        var result = await _ledgerReadStore.GetByDateRangeAsync(fromUtc, toUtc, page, pageSize, cancellationToken);
        return Result.Success(result);
    }
}
