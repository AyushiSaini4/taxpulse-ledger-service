using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaxPulse.Domain.Entities;
using TaxPulse.Domain.ValueObjects;
using PropertyAccessMode = Microsoft.EntityFrameworkCore.PropertyAccessMode;

namespace TaxPulse.Infrastructure.Persistence.Configurations;

public sealed class JurisdictionConfiguration : IEntityTypeConfiguration<Jurisdiction>
{
    public void Configure(EntityTypeBuilder<Jurisdiction> builder)
    {
        builder.ToTable("jurisdictions");
        builder.HasKey(j => j.Id);

        builder.Property(j => j.Code)
            .HasConversion(code => code.Value, value => JurisdictionCode.Create(value).Value)
            .HasColumnName("code")
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(j => j.Code).IsUnique();

        builder.Property(j => j.DisplayName).HasColumnName("display_name").HasMaxLength(256).IsRequired();
        builder.Property(j => j.RoundingMode).HasColumnName("rounding_mode").HasConversion<string>().HasMaxLength(32);

        // "Rules" is exposed as a read-only IReadOnlyCollection wrapping the
        // private "_rules" backing field; EF reads/writes the field directly
        // so the aggregate's encapsulation isn't broken by the ORM.
        builder.HasMany<TaxRule>("_rules")
            .WithOne()
            .HasForeignKey(r => r.JurisdictionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation("_rules").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
