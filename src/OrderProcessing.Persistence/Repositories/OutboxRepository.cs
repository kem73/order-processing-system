using Microsoft.EntityFrameworkCore;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Models;
using OrderProcessing.Persistence.Entities;

namespace OrderProcessing.Persistence.Repositories;

public sealed class OutboxRepository(ApplicationDbContext context) : IOutboxRepository
{
    public async Task AddAsync(OutboxMessage message, CancellationToken cancellationToken = default)
    {
        await context.OutboxMessages.AddAsync(new OutboxMessageEntity
        {
            Id = message.Id,
            EventType = message.EventType,
            Payload = message.Payload,
            OccurredOn = message.OccurredOn,
            RetryCount = message.RetryCount
        }, cancellationToken);
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetPendingMessagesAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        var entities = await context.OutboxMessages
            .Where(m => m.ProcessedOn == null && m.RetryCount < 5)
            .OrderBy(m => m.OccurredOn)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToMessage).ToList();
    }

    public async Task MarkAsPublishedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await context.OutboxMessages.FindAsync([id], cancellationToken);
        if (entity is not null)
            entity.ProcessedOn = DateTime.UtcNow;
    }

    public async Task MarkAsFailedAsync(Guid id, string error, CancellationToken cancellationToken = default)
    {
        var entity = await context.OutboxMessages.FindAsync([id], cancellationToken);
        if (entity is not null)
        {
            entity.RetryCount++;
            entity.Error = error;
        }
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetRetryableMessagesAsync(int batchSize, CancellationToken cancellationToken = default)
    {
        var entities = await context.OutboxMessages
            .Where(m => m.ProcessedOn == null && m.RetryCount > 0 && m.RetryCount < 5)
            .OrderBy(m => m.OccurredOn)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        return entities.Select(MapToMessage).ToList();
    }

    public async Task ResetForRetryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await context.OutboxMessages.FindAsync([id], cancellationToken);
        if (entity is not null)
            entity.Error = null;
    }

    private static OutboxMessage MapToMessage(OutboxMessageEntity e) => new()
    {
        Id = e.Id,
        EventType = e.EventType,
        Payload = e.Payload,
        OccurredOn = e.OccurredOn,
        RetryCount = e.RetryCount,
        Error = e.Error
    };
}
