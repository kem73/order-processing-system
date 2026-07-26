using System.Text.Json;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Common.Models;
using OrderProcessing.Application.Common.Notifications;
using OrderProcessing.Infrastructure.Messaging;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Infrastructure.Events;

public sealed class DomainEventDispatcher(
    IOutboxRepository outboxRepository,
    IUnitOfWork unitOfWork,
    IPublisher publisher) : IDomainEventDispatcher
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public async Task DispatchAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
    {
        foreach (var domainEvent in domainEvents)
        {
            var outboxMessage = new OutboxMessage
            {
                EventType = domainEvent.EventType,
                Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), JsonOptions),
                OccurredOn = domainEvent.OccurredOn
            };

            await outboxRepository.AddAsync(outboxMessage, cancellationToken);

            var notificationType = typeof(DomainEventNotification<>).MakeGenericType(domainEvent.GetType());
            var notification = Activator.CreateInstance(notificationType, domainEvent)!;
            await publisher.Publish(notification, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
