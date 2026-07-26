using MediatR;
using Microsoft.Extensions.Logging;
using OrderProcessing.Application.Common.Notifications;
using OrderProcessing.Domain.Events;

namespace OrderProcessing.Application.Features.Inventory.EventHandlers;

public sealed class InventoryReservedEventHandler(ILogger<InventoryReservedEventHandler> logger)
    : INotificationHandler<DomainEventNotification<InventoryReservedEvent>>
{
    public Task Handle(DomainEventNotification<InventoryReservedEvent> notification, CancellationToken cancellationToken)
    {
        logger.LogInformation("Inventory reserved: product {ProductId}, qty {Quantity} for order {OrderId}",
            notification.DomainEvent.ProductId, notification.DomainEvent.Quantity, notification.DomainEvent.OrderId);
        return Task.CompletedTask;
    }
}

public sealed class InventoryReleasedEventHandler(ILogger<InventoryReleasedEventHandler> logger)
    : INotificationHandler<DomainEventNotification<InventoryReleasedEvent>>
{
    public Task Handle(DomainEventNotification<InventoryReleasedEvent> notification, CancellationToken cancellationToken)
    {
        logger.LogInformation("Inventory released: product {ProductId}, qty {Quantity} for order {OrderId}",
            notification.DomainEvent.ProductId, notification.DomainEvent.Quantity, notification.DomainEvent.OrderId);
        return Task.CompletedTask;
    }
}
