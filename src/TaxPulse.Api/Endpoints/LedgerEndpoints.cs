using MediatR;
using TaxPulse.Api.ErrorHandling;
using TaxPulse.Application.Invoices.Dtos;
using TaxPulse.Application.Invoices.Queries;

namespace TaxPulse.Api.Endpoints;

public static class LedgerEndpoints
{
    public static IEndpointRouteBuilder MapLedgerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/ledger")
            .WithTags("Ledger")
            .RequireAuthorization();

        group.MapGet("/entries/by-invoice/{invoiceId:guid}", GetByInvoice)
            .WithName("GetLedgerEntriesByInvoice")
            .WithSummary("Returns the immutable posted ledger entries for a single invoice (audit-trail drill-down).")
            .Produces<IReadOnlyList<LedgerEntryDto>>(StatusCodes.Status200OK);

        group.MapGet("/entries/export", ExportByDateRange)
            .WithName("ExportLedgerEntries")
            .WithSummary("Exports posted ledger entries for a date range, paged — the audit-trail export endpoint.")
            .Produces<IReadOnlyList<LedgerEntryDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return app;
    }

    private static async Task<IResult> GetByInvoice(
        Guid invoiceId,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetLedgerEntriesQuery(invoiceId, null, null), cancellationToken);
        return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblemResult(httpContext);
    }

    private static async Task<IResult> ExportByDateRange(
        DateTimeOffset? from,
        DateTimeOffset? to,
        int page,
        int pageSize,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var query = new GetLedgerEntriesQuery(
            InvoiceId: null,
            FromUtc: from,
            ToUtc: to,
            Page: page == 0 ? 1 : page,
            PageSize: pageSize == 0 ? 100 : pageSize);

        var result = await sender.Send(query, cancellationToken);
        return result.IsSuccess ? Results.Ok(result.Value) : result.Error.ToProblemResult(httpContext);
    }
}
