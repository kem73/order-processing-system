# EF Core Migrations

The `InitialCreate` migration applies `scripts/schema-full.sql` on startup via `Database.MigrateAsync()`.

## Regenerate migrations (recommended after schema changes)

```bash
dotnet ef migrations add <MigrationName> \
  --project src/OrderProcessing.Persistence \
  --startup-project src/OrderProcessing.Api

dotnet ef database update \
  --project src/OrderProcessing.Persistence \
  --startup-project src/OrderProcessing.Api
```

The application calls `Database.MigrateAsync()` on startup. The `EnsureCreated` fallback has been removed.
