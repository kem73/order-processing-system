using FluentValidation;

namespace OrderProcessing.Application.Features.Orders.Commands.PackOrder;

public sealed class PackOrderCommandValidator : AbstractValidator<PackOrderCommand>
{
    public PackOrderCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
    }
}
