using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaxPulse.Domain.Entities;

namespace TaxPulse.Infrastructure.Persistence.Configurations;

public sealed class TaxRuleConfiguration : IEntityTypeConfiguration<TaxRule>
{
    public void Configure(EntityTypeBuilder<TaxRule> builder)
    {
        builder.ToTable("tax_rules");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.JurisdictionId).HasColumnName("jurisdiction_id");
        builder.Property(r => r.ComponentType).HasColumnName("component_type").HasConversion<string>().HasMaxLength(32);
        builder.Property(r => r.RatePercentage).HasColumnName("rate_percentage").HasColumnType("decimal(9,4)");
        builder.Property(r => r.EffectiveFromUtc).HasColumnName("effective_from_utc");
        builder.Property(r => r.EffectiveToUtc).HasColumnName("effective_to_utc");

        builder.HasIndex(r => new { r.JurisdictionId, r.ComponentType, r.EffectiveFromUtc });
    }
}
