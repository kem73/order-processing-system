using FluentValidation;
using MediatR;
using OrderProcessing.Application.Common.Extensions;
using OrderProcessing.Application.Common.Interfaces.Repositories;
using OrderProcessing.Application.Common.Interfaces.Services;
using OrderProcessing.SharedKernel;

namespace OrderProcessing.Application.Features.Orders.Commands.AddOrderItem;

public sealed record AddOrderItemCommand(Guid OrderId, Guid ProductId, int Quantity) : IRequest<Result>;

public sealed class AddOrderItemCommandValidator : AbstractValidator<AddOrderItemCommand>
{
    public AddOrderItemCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class AddOrderItemCommandHandler(
    IOrderRepository orderRepository,
    IProductRepository productRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<AddOrderItemCommand, Result>
{
    public async Task<Result> Handle(AddOrderItemCommand request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, cancellationToken);
        if (order is null)
            return Result.Failure(Error.NotFound("Order.NotFound", "Order not found."));

        var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken);
        if (product is null)
            return Result.Failure(Error.NotFound("Product.NotFound", "Product not found."));

        if (!product.CanBeOrdered())
            return Result.Failure(Error.Validation("Product.Archived", "Archived products cannot be ordered."));

        var domainResult = DomainResultExtensions.Execute(() =>
            order.AddItem(product.Id, product.Name, product.Sku, product.Price, request.Quantity));
        if (domainResult.IsFailure)
            return domainResult;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
