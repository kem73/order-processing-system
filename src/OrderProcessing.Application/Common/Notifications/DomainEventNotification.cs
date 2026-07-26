using MediatR;
using OrderProcessing.SharedKernel;

using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Common.Notifications;

public sealed record DomainEventNotification<TDomainEvent>(TDomainEvent DomainEvent) : INotification
    where TDomainEvent : IDomainEvent;
