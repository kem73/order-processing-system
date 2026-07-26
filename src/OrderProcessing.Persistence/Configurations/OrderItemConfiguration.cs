using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderProcessing.Domain.Entities.Orders;

namespace OrderProcessing.Persistence.Configurations;

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.ProductName).HasColumnName("product_name").HasMaxLength(200);
        builder.OwnsOne(i => i.Sku, s => s.Property(x => x.Value).HasColumnName("sku").HasMaxLength(50));
        builder.OwnsOne(i => i.UnitPrice, m =>
        {
            m.Property(x => x.Amount).HasColumnName("unit_price").HasPrecision(18, 2);
            m.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3);
        });
        builder.Property(i => i.Quantity).HasColumnName("quantity");
        builder.Ignore(i => i.LineTotal);
        builder.HasIndex(i => new { i.OrderId, i.ProductId }).IsUnique();
    }
}
