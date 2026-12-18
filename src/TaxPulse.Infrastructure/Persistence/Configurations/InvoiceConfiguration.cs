using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaxPulse.Domain.Entities;
using TaxPulse.Domain.ValueObjects;
using PropertyAccessMode = Microsoft.EntityFrameworkCore.PropertyAccessMode;

namespace TaxPulse.Infrastructure.Persistence.Configurations;

public sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("invoices");
        builder.HasKey(i => i.Id);

        // Optimistic concurrency: prevents a second Post() (e.g. a racing
        // duplicate request that slipped past the idempotency reservation)
        // from silently overwriting a just-posted invoice.
        builder.Property(i => i.RowVersion).IsRowVersion();

        builder.Property(i => i.CustomerReference).HasColumnName("customer_reference").HasMaxLength(256).IsRequired();

        builder.Property(i => i.JurisdictionCode)
            .HasConversion(code => code.Value, value => JurisdictionCode.Create(value).Value)
            .HasColumnName("jurisdiction_code")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(i => i.CurrencyCode).HasColumnName("currency_code").HasMaxLength(3).IsRequired();

        builder.Property(i => i.IdempotencyKey)
            .HasConversion(key => key.Value, value => IdempotencyKey.Create(value).Value)
            .HasColumnName("idempotency_key")
            .HasMaxLength(128)
            .IsRequired();

        builder.HasIndex(i => i.IdempotencyKey).IsUnique();

        builder.Property(i => i.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(16);
        builder.Property(i => i.CreatedAtUtc).HasColumnName("created_at_utc");
        builder.Property(i => i.PostedAtUtc).HasColumnName("posted_at_utc");

        builder.OwnsOne(i => i.TaxableTotal, money =>
        {
            money.Property(m => m.MinorUnits).HasColumnName("taxable_total_minor_units");
            money.Property(m => m.CurrencyCode).HasColumnName("taxable_total_currency").HasMaxLength(3);
        });

        builder.OwnsOne(i => i.TaxTotal, money =>
        {
            money.Property(m => m.MinorUnits).HasColumnName("tax_total_minor_units");
            money.Property(m => m.CurrencyCode).HasColumnName("tax_total_currency").HasMaxLength(3);
        });

        builder.OwnsOne(i => i.GrandTotal, money =>
        {
            money.Property(m => m.MinorUnits).HasColumnName("grand_total_minor_units");
            money.Property(m => m.CurrencyCode).HasColumnName("grand_total_currency").HasMaxLength(3);
        });

        builder.HasMany<InvoiceLine>("_lines")
            .WithOne()
            .HasForeignKey(l => l.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation("_lines").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany<LedgerEntry>("_ledgerEntries")
            .WithOne()
            .HasForeignKey(e => e.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict); // ledger history must survive even if an invoice row were ever removed

        builder.Navigation("_ledgerEntries").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(i => i.DomainEvents);
    }
}
