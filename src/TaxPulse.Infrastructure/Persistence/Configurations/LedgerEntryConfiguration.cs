using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaxPulse.Domain.Entities;

namespace TaxPulse.Infrastructure.Persistence.Configurations;

public sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("ledger_entries");
        builder.HasKey(e => e.Id);

        // Immutability-by-convention: posted entries are never UPDATEd by the
        // application (see LedgerEntry.Reverse, which creates a new row);
        // RowVersion is still tracked so EF detects any unexpected mutation.
        builder.Property(e => e.RowVersion).IsRowVersion();

        builder.Property(e => e.InvoiceId).HasColumnName("invoice_id");
        builder.Property(e => e.EntryType).HasColumnName("entry_type").HasConversion<string>().HasMaxLength(16);
        builder.Property(e => e.GlCode).HasColumnName("gl_code").HasMaxLength(64).IsRequired();
        builder.Property(e => e.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(16);
        builder.Property(e => e.ReversalOfEntryId).HasColumnName("reversal_of_entry_id");
        builder.Property(e => e.PostedAtUtc).HasColumnName("posted_at_utc");

        builder.OwnsOne(e => e.Amount, money =>
        {
            money.Property(m => m.MinorUnits).HasColumnName("amount_minor_units");
            money.Property(m => m.CurrencyCode).HasColumnName("amount_currency").HasMaxLength(3);
        });

        builder.HasIndex(e => e.InvoiceId);
        builder.HasIndex(e => e.PostedAtUtc);

        builder.Ignore(e => e.DomainEvents);
    }
}
