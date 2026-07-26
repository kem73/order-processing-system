using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Extensions;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Orders.Commands.UpdateOrderQuantity;

public sealed record UpdateOrderQuantityCommand(Guid OrderId, Guid ProductId, int Quantity) : IRequest<Result>;

public sealed class UpdateOrderQuantityCommandValidator : AbstractValidator<UpdateOrderQuantityCommand>
{
    public UpdateOrderQuantityCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateOrderQuantityCommandHandler(IOrderRepository orderRepository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateOrderQuantityCommand, Result>
{
    public async Task<Result> Handle(UpdateOrderQuantityCommand request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            return Result.Failure(Error.NotFound("Order.NotFound", "Order not found."));

        var domainResult = DomainResultExtensions.Execute(() => order.ChangeQuantity(request.ProductId, request.Quantity));
        if (domainResult.IsFailure)
            return domainResult;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
