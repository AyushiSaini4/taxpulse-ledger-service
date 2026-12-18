using TaxPulse.Application.Abstractions.Messaging;
using TaxPulse.Application.Invoices.Dtos;

namespace TaxPulse.Application.Invoices.Queries;

/// <summary>Drives the audit-trail export endpoint. Either InvoiceId is set
/// (single-invoice drill-down) or the date range + paging params are used
/// (bulk export for a period).</summary>
public sealed record GetLedgerEntriesQuery(
    Guid? InvoiceId,
    DateTimeOffset? FromUtc,
    DateTimeOffset? ToUtc,
    int Page = 1,
    int PageSize = 100) : IQuery<IReadOnlyList<LedgerEntryDto>>;
