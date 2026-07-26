using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Infrastructure.Messaging;
using OrderProcessing.Persistence;

namespace OrderProcessing.Infrastructure.Events;

public sealed class OutboxPublisherJob(
    IOutboxRepository outboxRepository,
    IMessagePublisher messagePublisher,
    IUnitOfWork unitOfWork,
    ILogger<OutboxPublisherJob> logger)
{
    public async Task PublishPendingEventsAsync(CancellationToken cancellationToken = default)
    {
        var messages = await outboxRepository.GetPendingMessagesAsync(50, cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                var routingKey = MessageRouting.GetRoutingKey(message.EventType);
                var payload = System.Text.Json.JsonSerializer.Deserialize<object>(message.Payload)!;
                await messagePublisher.PublishAsync(MessageRouting.Exchange, routingKey, payload, cancellationToken);
                await outboxRepository.MarkAsPublishedAsync(message.Id, cancellationToken);
                logger.LogInformation("Published outbox message {MessageId} ({EventType})", message.Id, message.EventType);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to publish outbox message {MessageId}", message.Id);
                await outboxRepository.MarkAsFailedAsync(message.Id, ex.Message, cancellationToken);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

public sealed class BackgroundJobs(
    IOutboxRepository outboxRepository,
    OutboxPublisherJob outboxPublisher,
    ApplicationDbContext dbContext,
    ILogger<BackgroundJobs> logger)
{
    public async Task RetryFailedMessagesAsync(CancellationToken cancellationToken = default)
    {
        var retryable = await outboxRepository.GetRetryableMessagesAsync(100, cancellationToken);
        logger.LogInformation("Retrying {Count} failed outbox messages", retryable.Count);

        foreach (var message in retryable)
            await outboxRepository.ResetForRetryAsync(message.Id, cancellationToken);

        await outboxPublisher.PublishPendingEventsAsync(cancellationToken);
    }

    public async Task GenerateDailySalesReportAsync(CancellationToken cancellationToken = default)
    {
        var yesterday = DateTime.UtcNow.Date.AddDays(-1);
        var report = await dbContext.Orders
            .Where(o => o.PaidAt >= yesterday && o.PaidAt < yesterday.AddDays(1))
            .GroupBy(o => 1)
            .Select(g => new { Count = g.Count(), Revenue = g.Sum(o => o.TotalAmount.Amount) })
            .FirstOrDefaultAsync(cancellationToken);

        logger.LogInformation(
            "Daily sales report for {Date}: {Count} orders, revenue {Revenue:C}",
            yesterday, report?.Count ?? 0, report?.Revenue ?? 0);
    }

    public async Task CleanExpiredTokensAsync(CancellationToken cancellationToken = default)
    {
        var expired = await dbContext.RefreshTokens
            .Where(t => t.ExpiresAt < DateTime.UtcNow.AddDays(-30))
            .ExecuteDeleteAsync(cancellationToken);

        logger.LogInformation("Cleaned {Count} expired refresh tokens", expired);
    }
}
