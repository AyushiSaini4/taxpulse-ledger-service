using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace TaxPulse.Api.ErrorHandling;

/// <summary>
/// Catches any exception that escapes a handler (i.e. a genuine bug or
/// infrastructure fault, as opposed to an expected business-rule failure
/// already modelled as Result.Failure) and converts it to a generic 500
/// ProblemDetails response, never leaking exception details to the client.
/// The real exception is logged with the request's correlation ID for
/// server-side diagnosis.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var correlationId = httpContext.Items.TryGetValue("CorrelationId", out var cid) ? cid : null;

        _logger.LogError(exception, "Unhandled exception. CorrelationId={CorrelationId}", correlationId);

        var problemDetails = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "An unexpected error occurred.",
            Type = "https://taxpulse.dev/errors/unhandled",
            Instance = httpContext.Request.Path
        };
        problemDetails.Extensions["correlationId"] = correlationId;

        httpContext.Response.StatusCode = problemDetails.Status.Value;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}
