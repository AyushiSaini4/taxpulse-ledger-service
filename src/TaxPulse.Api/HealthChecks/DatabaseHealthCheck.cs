using Microsoft.Extensions.Diagnostics.HealthChecks;
using TaxPulse.Infrastructure.Persistence;

namespace TaxPulse.Api.HealthChecks;

/// <summary>Readiness check: can we open a connection to the configured database?
/// Tagged "ready" so it participates in /health/ready but not /health/live.</summary>
public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly TaxPulseDbContext _dbContext;

    public DatabaseHealthCheck(TaxPulseDbContext dbContext) => _dbContext = dbContext;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _dbContext.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Database connection OK.")
                : HealthCheckResult.Unhealthy("Database connection failed.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database connection threw an exception.", ex);
        }
    }
}
