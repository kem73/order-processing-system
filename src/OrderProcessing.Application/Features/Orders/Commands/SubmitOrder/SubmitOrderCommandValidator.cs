using FluentValidation;

namespace OrderProcessing.Application.Features.Orders.Commands.SubmitOrder;

public sealed class SubmitOrderCommandValidator : AbstractValidator<SubmitOrderCommand>
{
    public SubmitOrderCommandValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
    }
}
