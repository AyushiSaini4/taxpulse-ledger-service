using Microsoft.AspNetCore.Mvc;
using TaxPulse.Domain.Common;

namespace TaxPulse.Api.ErrorHandling;

/// <summary>
/// Maps a failed domain/application Result into an RFC 7807 ProblemDetails
/// response with the correct HTTP status code per ErrorType, so every
/// expected failure path (validation, not-found, conflict) produces a
/// consistent, machine-parseable error shape instead of an ad-hoc 400/500.
/// </summary>
public static class ResultToProblemDetailsMapper
{
    public static IResult ToProblemResult(this Error error, HttpContext httpContext)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };

        var problemDetails = new ProblemDetails
        {
            Title = error.Type.ToString(),
            Detail = error.Message,
            Status = statusCode,
            Type = $"https://taxpulse.dev/errors/{error.Code}",
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["errorCode"] = error.Code;
        problemDetails.Extensions["correlationId"] = httpContext.Items.TryGetValue("CorrelationId", out var cid) ? cid : null;

        return Results.Problem(
            detail: problemDetails.Detail,
            instance: problemDetails.Instance,
            statusCode: problemDetails.Status,
            title: problemDetails.Title,
            type: problemDetails.Type,
            extensions: problemDetails.Extensions);
    }
}
