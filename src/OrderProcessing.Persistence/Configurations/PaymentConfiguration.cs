using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderProcessing.Domain.Entities.Payments;

namespace OrderProcessing.Persistence.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.OrderId).HasColumnName("order_id");
        builder.HasIndex(p => p.OrderId);
        builder.OwnsOne(p => p.Amount, m =>
        {
            m.Property(x => x.Amount).HasColumnName("amount").HasPrecision(18, 2);
            m.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3);
        });
        builder.Property(p => p.Status).HasColumnName("status").HasConversion<string>();
        builder.Property(p => p.PaymentReference).HasColumnName("payment_reference").HasMaxLength(100);
        builder.HasIndex(p => p.PaymentReference).IsUnique();
        builder.Property(p => p.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(128);
        builder.HasIndex(p => p.IdempotencyKey).IsUnique().HasFilter("idempotency_key IS NOT NULL");
        builder.Property(p => p.GatewayTransactionId).HasColumnName("gateway_transaction_id").HasMaxLength(200);
        builder.Property(p => p.FailureReason).HasColumnName("failure_reason").HasMaxLength(500);
        builder.Property(p => p.CreatedAt).HasColumnName("created_at");
        builder.Property(p => p.ProcessedAt).HasColumnName("processed_at");
        builder.HasMany(p => p.History).WithOne().HasForeignKey(h => h.PaymentId);
        builder.Navigation(p => p.History).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
