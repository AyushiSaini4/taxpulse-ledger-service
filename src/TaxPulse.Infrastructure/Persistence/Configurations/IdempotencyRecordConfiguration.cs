using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaxPulse.Infrastructure.Idempotency;

namespace TaxPulse.Infrastructure.Persistence.Configurations;

public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("idempotency_records");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Key).HasColumnName("key").HasMaxLength(128).IsRequired();
        builder.Property(r => r.Scope).HasColumnName("scope").HasMaxLength(64).IsRequired();
        builder.Property(r => r.ReservedAtUtc).HasColumnName("reserved_at_utc");
        builder.Property(r => r.CompletedAtUtc).HasColumnName("completed_at_utc");
        builder.Property(r => r.ResponseBodyJson).HasColumnName("response_body_json");

        // The uniqueness guarantee idempotency depends on: a second concurrent
        // reservation attempt for the same (key, scope) fails at the database
        // with a unique-constraint violation, which TryReserveAsync translates
        // into "false" rather than letting the handler run twice.
        builder.HasIndex(r => new { r.Key, r.Scope }).IsUnique();
    }
}
