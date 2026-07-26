using Microsoft.EntityFrameworkCore;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Domain.Entities.Identity;
using OrderProcessing.Domain.Entities.Inventory;
using OrderProcessing.Domain.Entities.Products;
using OrderProcessing.Domain.Enums;
using OrderProcessing.Domain.ValueObjects;

namespace OrderProcessing.Persistence.Seeding;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, IPasswordHasher passwordHasher)
    {
        if (await context.Users.AnyAsync())
            return;

        var admin = User.Create(
            Email.Create("admin@orderprocessing.com").Value,
            passwordHasher.Hash("Admin@12345"),
            "System", "Admin", UserRole.Admin);

        var warehouseManager = User.Create(
            Email.Create("warehouse@orderprocessing.com").Value,
            passwordHasher.Hash("Warehouse@12345"),
            "Warehouse", "Manager", UserRole.WarehouseManager);

        var customer = User.Create(
            Email.Create("customer@orderprocessing.com").Value,
            passwordHasher.Hash("Customer@12345"),
            "John", "Customer", UserRole.Customer);

        var support = User.Create(
            Email.Create("support@orderprocessing.com").Value,
            passwordHasher.Hash("Support@12345"),
            "Support", "Agent", UserRole.SupportAgent);

        await context.Users.AddRangeAsync(admin, warehouseManager, customer, support);

        var products = new[]
        {
            Product.Create("Wireless Headphones", "Premium noise-cancelling headphones",
                ProductSku.Create("WH-1000-XM5").Value, Money.Create(349.99m).Value),
            Product.Create("Mechanical Keyboard", "RGB mechanical gaming keyboard",
                ProductSku.Create("KB-MX-PRO").Value, Money.Create(129.99m).Value),
            Product.Create("USB-C Hub", "7-in-1 USB-C hub adapter",
                ProductSku.Create("HUB-7IN1").Value, Money.Create(49.99m).Value),
            Product.Create("Monitor Stand", "Adjustable aluminum monitor stand",
                ProductSku.Create("MS-ALU-01").Value, Money.Create(79.99m).Value),
            Product.Create("Webcam HD", "1080p HD webcam with microphone",
                ProductSku.Create("WC-HD-1080").Value, Money.Create(89.99m).Value)
        };

        await context.Products.AddRangeAsync(products);

        foreach (var product in products)
        {
            var inventory = InventoryItem.Create(product.Id, Random.Shared.Next(50, 200));
            await context.InventoryItems.AddAsync(inventory);
        }

        await context.SaveChangesAsync();
    }
}
