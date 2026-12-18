namespace TaxPulse.Api.Middleware;

/// <summary>
/// Adds a conservative baseline set of security headers to every response.
/// This is a pure API (no HTML rendered), so CSP is locked down to
/// default-src 'none'; adjust only if Swagger UI is exposed outside
/// Development (prefer leaving it Development-only, see Program.cs).
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
            headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";
            headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
            return Task.CompletedTask;
        });

        await _next(context);
    }
}
