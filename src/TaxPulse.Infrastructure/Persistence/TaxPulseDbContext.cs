using Microsoft.EntityFrameworkCore;
using TaxPulse.Domain.Entities;
using TaxPulse.Infrastructure.Idempotency;

namespace TaxPulse.Infrastructure.Persistence;

public sealed class TaxPulseDbContext : DbContext
{
    public TaxPulseDbContext(DbContextOptions<TaxPulseDbContext> options) : base(options)
    {
    }

    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();
    public DbSet<Jurisdiction> Jurisdictions => Set<Jurisdiction>();
    public DbSet<TaxRule> TaxRules => Set<TaxRule>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaxPulseDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
