using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderProcessing.Domain.Entities.Inventory;

namespace OrderProcessing.Persistence.Configurations;

public sealed class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> builder)
    {
        builder.ToTable("inventory_items");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.ProductId).HasColumnName("product_id");
        builder.HasIndex(i => i.ProductId).IsUnique();
        builder.Property(i => i.QuantityOnHand).HasColumnName("quantity_on_hand");
        builder.Property(i => i.QuantityReserved).HasColumnName("quantity_reserved");
        builder.Property(i => i.RowVersion).HasColumnName("row_version").IsRowVersion();
        builder.Property(i => i.CreatedAt).HasColumnName("created_at");
        builder.HasMany(i => i.History).WithOne().HasForeignKey(h => h.InventoryItemId);
        builder.Navigation(i => i.History).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(i => i.AvailableQuantity);
    }
}
