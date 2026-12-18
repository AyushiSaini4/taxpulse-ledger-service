using MediatR;
using TaxPulse.Api.ErrorHandling;
using TaxPulse.Application.Invoices.Commands;
using TaxPulse.Application.Invoices.Dtos;

namespace TaxPulse.Api.Endpoints;

public static class InvoiceEndpoints
{
    public static IEndpointRouteBuilder MapInvoiceEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/invoices")
            .WithTags("Invoices")
            .RequireAuthorization();

        group.MapPost("/", PostInvoice)
            .WithName("PostInvoice")
            .WithSummary("Ingests an invoice and posts it to the ledger with split-rate tax calculation.")
            .Produces<PostInvoiceResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> PostInvoice(
        PostInvoiceRequest request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new PostInvoiceCommand(request), cancellationToken);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : result.Error.ToProblemResult(httpContext);
    }
}
