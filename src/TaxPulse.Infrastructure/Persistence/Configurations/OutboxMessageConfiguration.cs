using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace TaxPulse.Infrastructure.Persistence.Configurations;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Type).HasColumnName("type").HasMaxLength(256).IsRequired();
        builder.Property(m => m.PayloadJson).HasColumnName("payload_json").IsRequired();
        builder.Property(m => m.OccurredOnUtc).HasColumnName("occurred_on_utc");
        builder.Property(m => m.ProcessedAtUtc).HasColumnName("processed_at_utc");
        builder.Property(m => m.Error).HasColumnName("error").HasMaxLength(2048);
        builder.Property(m => m.RetryCount).HasColumnName("retry_count");

        // The dispatcher's poll query is "WHERE processed_at_utc IS NULL ORDER BY occurred_on_utc";
        // this partial-intent index keeps that query fast as the table grows.
        builder.HasIndex(m => new { m.ProcessedAtUtc, m.OccurredOnUtc });
    }
}
