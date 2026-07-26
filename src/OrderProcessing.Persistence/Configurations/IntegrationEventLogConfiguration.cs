using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderProcessing.Persistence.Entities;

namespace OrderProcessing.Persistence.Configurations;

public sealed class IntegrationEventLogConfiguration : IEntityTypeConfiguration<IntegrationEventLog>
{
    public void Configure(EntityTypeBuilder<IntegrationEventLog> builder)
    {
        builder.ToTable("integration_event_logs");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");
        builder.Property(e => e.ConsumerName).HasColumnName("consumer_name").HasMaxLength(100).IsRequired();
        builder.Property(e => e.RoutingKey).HasColumnName("routing_key").HasMaxLength(200).IsRequired();
        builder.Property(e => e.EventType).HasColumnName("event_type").HasMaxLength(200).IsRequired();
        builder.Property(e => e.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
        builder.Property(e => e.ProcessedAt).HasColumnName("processed_at");
        builder.HasIndex(e => e.ProcessedAt);
        builder.HasIndex(e => e.RoutingKey);
    }
}
