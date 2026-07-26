using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Features.Inventory.Commands.ReserveStock;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Orders.Commands.ConfirmOrder;

public sealed record ConfirmOrderCommand(Guid OrderId) : IRequest<Result>;

public sealed class ConfirmOrderCommandValidator : AbstractValidator<ConfirmOrderCommand>
{
    public ConfirmOrderCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
    }
}

public sealed class ConfirmOrderCommandHandler(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    IMediator mediator,
    IDomainEventDispatcher domainEventDispatcher)
    : IRequestHandler<ConfirmOrderCommand, Result>
{
    public async Task<Result> Handle(ConfirmOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            return Result.Failure(Error.NotFound("Order.NotFound", "Order not found."));

        await unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            order.Confirm();

            foreach (var item in order.Items)
            {
                var reserveResult = await mediator.Send(new ReserveStockCommand(item.ProductId, item.Quantity, order.Id), cancellationToken);
                if (reserveResult.IsFailure)
                {
                    await unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return reserveResult;
                }
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await domainEventDispatcher.DispatchAsync(order.DomainEvents, cancellationToken);
            order.ClearDomainEvents();
            await unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch (Domain.Exceptions.BusinessRuleViolationException ex)
        {
            await unitOfWork.RollbackTransactionAsync(cancellationToken);
            return Result.Failure(Error.Validation(ex.Code, ex.Message));
        }

        return Result.Success();
    }
}
