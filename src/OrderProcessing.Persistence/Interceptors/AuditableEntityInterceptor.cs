using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OrderProcessing.Application.Common.Interfaces.Services;

namespace OrderProcessing.Persistence;

public sealed class AuditableEntityInterceptor(ICurrentUserService currentUser, IDateTimeProvider dateTime) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        UpdateEntities(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        UpdateEntities(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void UpdateEntities(DbContext? context)
    {
        if (context is null) return;

        foreach (var entry in context.ChangeTracker.Entries<SharedKernel.IAuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(nameof(SharedKernel.IAuditableEntity.CreatedAt)).CurrentValue = dateTime.UtcNow;
                entry.Property(nameof(SharedKernel.IAuditableEntity.CreatedBy)).CurrentValue = currentUser.Email;
            }

            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Property(nameof(SharedKernel.IAuditableEntity.UpdatedAt)).CurrentValue = dateTime.UtcNow;
                entry.Property(nameof(SharedKernel.IAuditableEntity.UpdatedBy)).CurrentValue = currentUser.Email;
            }
        }
    }
}

public sealed class DomainEventInterceptor : SaveChangesInterceptor
{
    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
