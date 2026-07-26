using MediatR;
using Microsoft.Extensions.Logging;
using OrderProcessing.Application.Common.Notifications;
using OrderProcessing.Domain.Events;

namespace OrderProcessing.Application.Features.Orders.EventHandlers;

public sealed class OrderCreatedEventHandler(ILogger<OrderCreatedEventHandler> logger)
    : INotificationHandler<DomainEventNotification<OrderCreatedEvent>>
{
    public Task Handle(DomainEventNotification<OrderCreatedEvent> notification, CancellationToken cancellationToken)
    {
        logger.LogInformation("Order created: {OrderNumber} for customer {CustomerId}",
            notification.DomainEvent.OrderNumber, notification.DomainEvent.CustomerId);
        return Task.CompletedTask;
    }
}

public sealed class OrderConfirmedEventHandler(ILogger<OrderConfirmedEventHandler> logger)
    : INotificationHandler<DomainEventNotification<OrderConfirmedEvent>>
{
    public Task Handle(DomainEventNotification<OrderConfirmedEvent> notification, CancellationToken cancellationToken)
    {
        logger.LogInformation("Order confirmed: {OrderNumber}, total {Total}",
            notification.DomainEvent.OrderNumber, notification.DomainEvent.TotalAmount);
        return Task.CompletedTask;
    }
}

public sealed class OrderPaidEventHandler(ILogger<OrderPaidEventHandler> logger)
    : INotificationHandler<DomainEventNotification<OrderPaidEvent>>
{
    public Task Handle(DomainEventNotification<OrderPaidEvent> notification, CancellationToken cancellationToken)
    {
        logger.LogInformation("Order paid: {OrderNumber}, ref {PaymentReference}",
            notification.DomainEvent.OrderNumber, notification.DomainEvent.PaymentReference);
        return Task.CompletedTask;
    }
}

public sealed class OrderShippedEventHandler(ILogger<OrderShippedEventHandler> logger)
    : INotificationHandler<DomainEventNotification<OrderShippedEvent>>
{
    public Task Handle(DomainEventNotification<OrderShippedEvent> notification, CancellationToken cancellationToken)
    {
        logger.LogInformation("Order shipped: {OrderNumber}, tracking {TrackingNumber}",
            notification.DomainEvent.OrderNumber, notification.DomainEvent.TrackingNumber);
        return Task.CompletedTask;
    }
}
