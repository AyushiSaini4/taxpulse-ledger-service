namespace TaxPulse.Application.Abstractions;

/// <summary>
/// Persists a record of (idempotency key, scope) -> result the first time a
/// command executes, so a retried request with the same key short-circuits
/// to the original response instead of re-running business logic.
/// Implementations must enforce uniqueness at the database level (unique
/// index on Key+Scope) — the in-process check here is a fast-path only and
/// is not sufficient under concurrent requests on its own.
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>Returns the cached response body for (key, scope) if a request
    /// with this key has already completed successfully, else null.</summary>
    Task<string?> TryGetCachedResponseAsync(string key, string scope, CancellationToken cancellationToken = default);

    /// <summary>Reserves the key before the handler runs so concurrent duplicate
    /// requests fail fast with a conflict rather than both executing. Returns
    /// false if the key is already reserved/completed.</summary>
    Task<bool> TryReserveAsync(string key, string scope, CancellationToken cancellationToken = default);

    /// <summary>Marks the reservation complete and stores the response body for
    /// future duplicate requests to replay.</summary>
    Task MarkCompletedAsync(string key, string scope, string responseBody, CancellationToken cancellationToken = default);
}
