using Microsoft.EntityFrameworkCore;
using TaxPulse.Application.Abstractions;
using TaxPulse.Infrastructure.Persistence;

namespace TaxPulse.Infrastructure.Idempotency;

public sealed class EfIdempotencyStore : IIdempotencyStore
{
    private readonly TaxPulseDbContext _dbContext;

    public EfIdempotencyStore(TaxPulseDbContext dbContext) => _dbContext = dbContext;

    public async Task<string?> TryGetCachedResponseAsync(string key, string scope, CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.IdempotencyRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Key == key && r.Scope == scope, cancellationToken);

        return record?.CompletedAtUtc is not null ? record.ResponseBodyJson : null;
    }

    public async Task<bool> TryReserveAsync(string key, string scope, CancellationToken cancellationToken = default)
    {
        var alreadyExists = await _dbContext.IdempotencyRecords
            .AsNoTracking()
            .AnyAsync(r => r.Key == key && r.Scope == scope, cancellationToken);

        if (alreadyExists) return false;

        _dbContext.IdempotencyRecords.Add(new IdempotencyRecord
        {
            Id = Guid.NewGuid(),
            Key = key,
            Scope = scope,
            ReservedAtUtc = DateTimeOffset.UtcNow
        });

        try
        {
            // Saved independently of the caller's main SaveChangesAsync so the
            // reservation is visible to a racing concurrent request immediately,
            // and so the unique index (Key, Scope) is what actually arbitrates
            // a dead heat between two requests carrying the same key.
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    public async Task MarkCompletedAsync(string key, string scope, string responseBody, CancellationToken cancellationToken = default)
    {
        var record = await _dbContext.IdempotencyRecords
            .FirstOrDefaultAsync(r => r.Key == key && r.Scope == scope, cancellationToken);

        if (record is null) return; // defensive: reservation should always exist by this point

        record.CompletedAtUtc = DateTimeOffset.UtcNow;
        record.ResponseBodyJson = responseBody;

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
