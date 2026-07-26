using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderProcessing.Domain.Entities.Payments;

namespace OrderProcessing.Persistence.Configurations;

public sealed class PaymentHistoryEntryConfiguration : IEntityTypeConfiguration<PaymentHistoryEntry>
{
    public void Configure(EntityTypeBuilder<PaymentHistoryEntry> builder)
    {
        builder.ToTable("payment_history");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Description).HasColumnName("description").HasMaxLength(500);
        builder.Property(h => h.OccurredAt).HasColumnName("occurred_at");
    }
}
