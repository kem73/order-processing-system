using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Extensions;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Orders.Commands.RemoveOrderItem;

public sealed record RemoveOrderItemCommand(Guid OrderId, Guid ProductId) : IRequest<Result>;

public sealed class RemoveOrderItemCommandValidator : AbstractValidator<RemoveOrderItemCommand>
{
    public RemoveOrderItemCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
    }
}

public sealed class RemoveOrderItemCommandHandler(IOrderRepository orderRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<RemoveOrderItemCommand, Result>
{
    public async Task<Result> Handle(RemoveOrderItemCommand request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            return Result.Failure(Error.NotFound("Order.NotFound", "Order not found."));

        var domainResult = DomainResultExtensions.Execute(() => order.RemoveItem(request.ProductId));
        if (domainResult.IsFailure)
            return domainResult;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
