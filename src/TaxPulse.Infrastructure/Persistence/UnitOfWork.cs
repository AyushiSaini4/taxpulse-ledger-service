using TaxPulse.Application.Abstractions;

namespace TaxPulse.Infrastructure.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly TaxPulseDbContext _dbContext;

    public UnitOfWork(TaxPulseDbContext dbContext) => _dbContext = dbContext;

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
