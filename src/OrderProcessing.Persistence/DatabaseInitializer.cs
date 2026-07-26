using Microsoft.Extensions.Logging;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Common.Interfaces;
using OrderProcessing.Persistence.Seeding;

namespace OrderProcessing.Persistence;

public sealed class DatabaseInitializer(
    ApplicationDbContext db,
    IPasswordHasher passwordHasher,
    ILogger<DatabaseInitializer> logger) : IDatabaseInitializer
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await db.Database.MigrateAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database migration failed");
            throw;
        }

        await DatabaseSeeder.SeedAsync(db, passwordHasher);
    }
}
