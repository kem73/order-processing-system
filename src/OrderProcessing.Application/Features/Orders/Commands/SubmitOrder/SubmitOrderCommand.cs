using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Orders.Commands.SubmitOrder;

public sealed record SubmitOrderCommand(Guid OrderId) : IRequest<Result>;

public sealed class SubmitOrderCommandHandler(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    IDomainEventDispatcher domainEventDispatcher)
    : IRequestHandler<SubmitOrderCommand, Result>
{
    public async Task<Result> Handle(SubmitOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            return Result.Failure(Error.NotFound("Order.NotFound", "Order not found."));

        try { order.Submit(); }
        catch (Domain.Exceptions.BusinessRuleViolationException ex)
        { return Result.Failure(Error.Validation(ex.Code, ex.Message)); }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await domainEventDispatcher.DispatchAsync(order.DomainEvents, cancellationToken);
        order.ClearDomainEvents();

        return Result.Success();
    }
}
