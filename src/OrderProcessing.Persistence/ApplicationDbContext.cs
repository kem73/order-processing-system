using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Common.Models;
using OrderProcessing.Domain.Entities.Identity;
using OrderProcessing.Domain.Entities.Inventory;
using OrderProcessing.Domain.Entities.Orders;
using OrderProcessing.Domain.Entities.Payments;
using OrderProcessing.Domain.Entities.Products;
using OrderProcessing.Persistence.Entities;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Persistence;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<InventoryHistory> InventoryHistory => Set<InventoryHistory>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentHistoryEntry> PaymentHistory => Set<PaymentHistoryEntry>();
    public DbSet<OutboxMessageEntity> OutboxMessages => Set<OutboxMessageEntity>();
    public DbSet<IntegrationEventLog> IntegrationEventLogs => Set<IntegrationEventLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        modelBuilder.Entity<RefreshToken>().HasQueryFilter(rt => rt.RevokedAt == null);

        base.OnModelCreating(modelBuilder);
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.Id == Guid.Empty)
                entry.Property(nameof(Entity.Id)).CurrentValue = Guid.NewGuid();
        }

        return await base.SaveChangesAsync(cancellationToken);
    }
}
