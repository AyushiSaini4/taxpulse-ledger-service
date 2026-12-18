namespace TaxPulse.Application.Abstractions;

/// <summary>
/// Commits all changes tracked by the current DbContext in a single
/// transaction. The SaveChanges interceptor (Infrastructure layer) drains
/// aggregate domain events into the outbox table as part of the same
/// transaction, so "invoice posted" and "outbox message written" can never
/// diverge.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
