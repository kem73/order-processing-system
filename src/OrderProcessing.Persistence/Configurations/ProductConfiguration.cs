using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderProcessing.Domain.Entities.Products;

namespace OrderProcessing.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
        builder.Property(p => p.Description).HasColumnName("description").HasMaxLength(2000);
        builder.OwnsOne(p => p.Sku, s =>
        {
            s.Property(x => x.Value).HasColumnName("sku").HasMaxLength(50).IsRequired();
            s.HasIndex(x => x.Value).IsUnique();
        });
        builder.OwnsOne(p => p.Price, m =>
        {
            m.Property(x => x.Amount).HasColumnName("price").HasPrecision(18, 2);
            m.Property(x => x.Currency).HasColumnName("currency").HasMaxLength(3).HasDefaultValue("USD");
        });
        builder.Property(p => p.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.CreatedAt).HasColumnName("created_at");
        builder.HasMany(p => p.Images).WithOne().HasForeignKey(i => i.ProductId);
        builder.Navigation(p => p.Images).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(p => p.Name).HasMethod("gin").HasOperators("gin_trgm_ops");
    }
}
