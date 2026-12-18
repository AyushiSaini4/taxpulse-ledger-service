using TaxPulse.Domain.Entities;

namespace TaxPulse.Application.Abstractions;

public interface IInvoiceRepository
{
    void Add(Invoice invoice);
    Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Invoice?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default);
}

public interface IJurisdictionRepository
{
    Task<Jurisdiction?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);
}
