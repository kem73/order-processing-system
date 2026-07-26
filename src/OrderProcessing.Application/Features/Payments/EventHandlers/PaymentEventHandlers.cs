using MediatR;
using Microsoft.Extensions.Logging;
using OrderProcessing.Application.Common.Notifications;
using OrderProcessing.Domain.Events;

namespace OrderProcessing.Application.Features.Payments.EventHandlers;

public sealed class PaymentSucceededEventHandler(ILogger<PaymentSucceededEventHandler> logger)
    : INotificationHandler<DomainEventNotification<PaymentSucceededEvent>>
{
    public Task Handle(DomainEventNotification<PaymentSucceededEvent> notification, CancellationToken cancellationToken)
    {
        logger.LogInformation("Payment succeeded: {PaymentReference} for order {OrderId}",
            notification.DomainEvent.PaymentReference, notification.DomainEvent.OrderId);
        return Task.CompletedTask;
    }
}

public sealed class PaymentFailedEventHandler(ILogger<PaymentFailedEventHandler> logger)
    : INotificationHandler<DomainEventNotification<PaymentFailedEvent>>
{
    public Task Handle(DomainEventNotification<PaymentFailedEvent> notification, CancellationToken cancellationToken)
    {
        logger.LogWarning("Payment failed for order {OrderId}: {Reason}",
            notification.DomainEvent.OrderId, notification.DomainEvent.Reason);
        return Task.CompletedTask;
    }
}
