using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderProcessing.Domain.Entities.Orders;

namespace OrderProcessing.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");
        builder.HasKey(o => o.Id);
        builder.OwnsOne(o => o.OrderNumber, n =>
        {
            n.Property(x => x.Value).HasColumnName("order_number").HasMaxLength(50).IsRequired();
            n.HasIndex(x => x.Value).IsUnique();
        });
        builder.Property(o => o.CustomerId).HasColumnName("customer_id");
        builder.Property(o => o.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
        builder.OwnsOne(o => o.SubTotal, m => ConfigureMoney(m, "sub_total"));
        builder.OwnsOne(o => o.TaxAmount, m => ConfigureMoney(m, "tax"));
        builder.OwnsOne(o => o.TotalAmount, m => ConfigureMoney(m, "total"));
        builder.OwnsOne(o => o.ShippingAddress, a =>
        {
            a.Property(x => x.Street).HasColumnName("shipping_street").HasMaxLength(200);
            a.Property(x => x.City).HasColumnName("shipping_city").HasMaxLength(100);
            a.Property(x => x.State).HasColumnName("shipping_state").HasMaxLength(100);
            a.Property(x => x.PostalCode).HasColumnName("shipping_postal_code").HasMaxLength(20);
            a.Property(x => x.Country).HasColumnName("shipping_country").HasMaxLength(100);
        });
        builder.Property(o => o.CreatedAt).HasColumnName("created_at");
        builder.Property(o => o.ConfirmedAt).HasColumnName("confirmed_at");
        builder.Property(o => o.PaidAt).HasColumnName("paid_at");
        builder.Property(o => o.ShippedAt).HasColumnName("shipped_at");
        builder.Property(o => o.DeliveredAt).HasColumnName("delivered_at");
        builder.Property(o => o.CancelledAt).HasColumnName("cancelled_at");
        builder.HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId);
        builder.Navigation(o => o.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasIndex(o => o.CustomerId);
        builder.HasIndex(o => o.Status);
        builder.HasIndex(o => o.CreatedAt);
    }

    private static void ConfigureMoney(OwnedNavigationBuilder<Order, Domain.ValueObjects.Money> money, string prefix)
    {
        money.Property(x => x.Amount).HasColumnName($"{prefix}_amount").HasPrecision(18, 2);
        money.Property(x => x.Currency).HasColumnName($"{prefix}_currency").HasMaxLength(3);
    }
}
