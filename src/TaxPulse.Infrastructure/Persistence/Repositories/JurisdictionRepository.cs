using Microsoft.EntityFrameworkCore;
using TaxPulse.Application.Abstractions;
using TaxPulse.Domain.Entities;
using TaxPulse.Domain.ValueObjects;

namespace TaxPulse.Infrastructure.Persistence.Repositories;

public sealed class JurisdictionRepository : IJurisdictionRepository
{
    private readonly TaxPulseDbContext _dbContext;

    public JurisdictionRepository(TaxPulseDbContext dbContext) => _dbContext = dbContext;

    public async Task<Jurisdiction?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var codeResult = JurisdictionCode.Create(code);
        if (codeResult.IsFailure) return null;

        return await _dbContext.Jurisdictions
            .Include("_rules")
            .FirstOrDefaultAsync(j => j.Code == codeResult.Value, cancellationToken);
    }
}
