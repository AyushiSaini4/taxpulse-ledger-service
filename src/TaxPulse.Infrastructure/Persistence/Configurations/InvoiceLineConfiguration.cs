using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaxPulse.Domain.Entities;

namespace TaxPulse.Infrastructure.Persistence.Configurations;

public sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ToTable("invoice_lines");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.InvoiceId).HasColumnName("invoice_id");
        builder.Property(l => l.Description).HasColumnName("description").HasMaxLength(512).IsRequired();
        builder.Property(l => l.Sku).HasColumnName("sku").HasMaxLength(128);
        builder.Property(l => l.Quantity).HasColumnName("quantity");

        builder.OwnsOne(l => l.NetAmount, money =>
        {
            money.Property(m => m.MinorUnits).HasColumnName("net_amount_minor_units");
            money.Property(m => m.CurrencyCode).HasColumnName("net_amount_currency").HasMaxLength(3);
        });
    }
}
