using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Domain.Entities.Orders;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Orders.Commands.ShipOrder;

public sealed record ShipOrderCommand(Guid OrderId, string TrackingNumber) : IRequest<Result>;

public sealed class ShipOrderCommandValidator : AbstractValidator<ShipOrderCommand>
{
    public ShipOrderCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.TrackingNumber).NotEmpty().MaximumLength(100);
    }
}

public sealed class ShipOrderCommandHandler(
    IOrderRepository orderRepository,
    IInventoryRepository inventoryRepository,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher domainEventDispatcher)
    : IRequestHandler<ShipOrderCommand, Result>
{
    public async Task<Result> Handle(ShipOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            return Result.Failure(Error.NotFound("Order.NotFound", "Order not found."));

        try { order.Ship(request.TrackingNumber); }
        catch (Domain.Exceptions.BusinessRuleViolationException ex)
        { return Result.Failure(Error.Validation(ex.Code, ex.Message)); }

        foreach (var item in order.Items)
        {
            var inventory = await inventoryRepository.GetByProductIdAsync(item.ProductId, cancellationToken);
            inventory?.DeductShipped(item.Quantity, order.Id);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await domainEventDispatcher.DispatchAsync(order.DomainEvents, cancellationToken);
        order.ClearDomainEvents();

        return Result.Success();
    }
}
