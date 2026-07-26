using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OrderProcessing.Domain.Exceptions;

namespace OrderProcessing.Persistence.Interceptors;

public sealed class ConcurrencyExceptionInterceptor : SaveChangesInterceptor
{
    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        if (eventData.Exception is DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException(
                "A concurrency conflict occurred. The record was modified by another process. Please retry.", ex);
        }

        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }
}
