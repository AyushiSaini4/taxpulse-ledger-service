using Microsoft.EntityFrameworkCore;
using TaxPulse.Application.Abstractions;
using TaxPulse.Domain.Entities;
using TaxPulse.Domain.ValueObjects;

namespace TaxPulse.Infrastructure.Persistence.Repositories;

public sealed class InvoiceRepository : IInvoiceRepository
{
    private readonly TaxPulseDbContext _dbContext;

    public InvoiceRepository(TaxPulseDbContext dbContext) => _dbContext = dbContext;

    public void Add(Invoice invoice) => _dbContext.Invoices.Add(invoice);

    public Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Invoices
            .Include("_lines")
            .Include("_ledgerEntries")
            .FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<Invoice?> GetByIdempotencyKeyAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        var keyResult = IdempotencyKey.Create(idempotencyKey);
        if (keyResult.IsFailure) return null;

        // Comparing the whole mapped IdempotencyKey value (not a nested member
        // access on it) is what lets EF translate this through the value
        // converter into a plain column comparison.
        return await _dbContext.Invoices
            .Include("_lines")
            .Include("_ledgerEntries")
            .FirstOrDefaultAsync(i => i.IdempotencyKey == keyResult.Value, cancellationToken);
    }
}
