using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderProcessing.Domain.Entities.Inventory;

namespace OrderProcessing.Persistence.Configurations;

public sealed class InventoryHistoryConfiguration : IEntityTypeConfiguration<InventoryHistory>
{
    public void Configure(EntityTypeBuilder<InventoryHistory> builder)
    {
        builder.ToTable("inventory_history");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.ChangeType).HasColumnName("change_type").HasConversion<string>();
        builder.Property(h => h.QuantityChanged).HasColumnName("quantity_changed");
        builder.Property(h => h.PreviousAvailable).HasColumnName("previous_available");
        builder.Property(h => h.NewAvailable).HasColumnName("new_available");
        builder.Property(h => h.Reason).HasColumnName("reason").HasMaxLength(500);
        builder.Property(h => h.OrderId).HasColumnName("order_id");
        builder.Property(h => h.OccurredAt).HasColumnName("occurred_at");
        builder.HasIndex(h => h.InventoryItemId);
        builder.HasIndex(h => h.OccurredAt);
    }
}
