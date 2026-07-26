using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Extensions;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.Application.Features.Inventory.Commands.ReleaseStock;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Orders.Commands.CancelOrder;

public sealed record CancelOrderCommand(Guid OrderId, string Reason) : IRequest<Result>;

public sealed class CancelOrderCommandValidator : AbstractValidator<CancelOrderCommand>
{
    public CancelOrderCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class CancelOrderCommandHandler(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    IMediator mediator,
    IDomainEventDispatcher domainEventDispatcher)
    : IRequestHandler<CancelOrderCommand, Result>
{
    public async Task<Result> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            return Result.Failure(Error.NotFound("Order.NotFound", "Order not found."));

        var domainResult = DomainResultExtensions.Execute(() => order.Cancel(request.Reason));
        if (domainResult.IsFailure)
            return domainResult;

        if (order.Status == Domain.Enums.OrderStatus.Cancelled)
        {
            foreach (var item in order.Items)
            {
                await mediator.Send(new ReleaseStockCommand(item.ProductId, item.Quantity, order.Id), cancellationToken);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await domainEventDispatcher.DispatchAsync(order.DomainEvents, cancellationToken);
        order.ClearDomainEvents();

        return Result.Success();
    }
}
