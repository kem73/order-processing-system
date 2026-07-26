using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderProcessing.Persistence.Entities;

namespace OrderProcessing.Persistence.Configurations;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessageEntity>
{
    public void Configure(EntityTypeBuilder<OutboxMessageEntity> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.EventType).HasColumnName("event_type").HasMaxLength(200);
        builder.Property(m => m.Payload).HasColumnName("payload").HasColumnType("jsonb");
        builder.Property(m => m.OccurredOn).HasColumnName("occurred_on");
        builder.Property(m => m.ProcessedOn).HasColumnName("processed_on");
        builder.Property(m => m.RetryCount).HasColumnName("retry_count");
        builder.Property(m => m.Error).HasColumnName("error").HasMaxLength(2000);
        builder.HasIndex(m => m.ProcessedOn).HasFilter("processed_on IS NULL");
        builder.HasIndex(m => m.Payload).HasMethod("gin");
    }
}
