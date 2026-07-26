using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Features.Orders;
using OrderProcessing.Application.Features.Orders.Models;
using OrderProcessing.Domain.Entities.Orders;
using OrderProcessing.Domain.ValueObjects;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Orders.Commands.CreateOrder;

public sealed record CreateOrderCommand(Guid CustomerId, AddressDto? ShippingAddress = null) : IRequest<Result<Guid>>;

public sealed class CreateOrderCommandValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
    }
}

public sealed class CreateOrderCommandHandler(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher domainEventDispatcher)
    : IRequestHandler<CreateOrderCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateOrderCommand request, CancellationToken cancellationToken)
    {
        Address? address = null;
        if (request.ShippingAddress is not null)
        {
            var addressResult = OrderAddressMapper.ToDomain(request.ShippingAddress);
            if (addressResult.IsFailure) return Result.Failure<Guid>(addressResult.Error);
            address = addressResult.Value;
        }

        var order = Order.Create(request.CustomerId, address);
        await orderRepository.AddAsync(order, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await domainEventDispatcher.DispatchAsync(order.DomainEvents, cancellationToken);
        order.ClearDomainEvents();

        return Result.Success(order.Id);
    }
}
