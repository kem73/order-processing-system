using Microsoft.EntityFrameworkCore;
using OrderProcessing.Application.Common.Interfaces;
using OrderProcessing.Application.Common.Models;
using OrderProcessing.Persistence.Entities;

namespace OrderProcessing.Persistence.Repositories;

public sealed class IntegrationEventLogRepository(ApplicationDbContext context) : IIntegrationEventLogRepository
{
    public async Task AddAsync(string consumerName, string routingKey, string eventType, string payload, CancellationToken cancellationToken = default)
    {
        await context.Set<IntegrationEventLog>().AddAsync(new IntegrationEventLog
        {
            ConsumerName = consumerName,
            RoutingKey = routingKey,
            EventType = eventType,
            Payload = payload
        }, cancellationToken);

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<IntegrationEventLogEntry>> GetRecentAsync(int count, CancellationToken cancellationToken = default) =>
        await context.Set<IntegrationEventLog>()
            .AsNoTracking()
            .OrderByDescending(e => e.ProcessedAt)
            .Take(count)
            .Select(e => new IntegrationEventLogEntry(e.Id, e.ConsumerName, e.RoutingKey, e.EventType, e.Payload, e.ProcessedAt))
            .ToListAsync(cancellationToken);
}
