using FluentAssertions;
using OrderProcessing.Domain.Entities.Orders;
using OrderProcessing.Domain.Entities.Payments;
using OrderProcessing.Domain.Exceptions;
using OrderProcessing.Domain.ValueObjects;

namespace OrderProcessing.UnitTests.Domain;

public class OrderLifecycleTests
{
    private static Order CreateOrderWithItem()
    {
        var order = Order.Create(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), "Item", ProductSku.Create("SKU-1").Value, Money.Create(100m).Value, 1);
        return order;
    }

    [Fact]
    public void SubmitOrder_FromDraft_ShouldMoveToPending()
    {
        var order = CreateOrderWithItem();
        order.Submit();
        order.Status.Should().Be(Domain.Enums.OrderStatus.Pending);
    }

    [Fact]
    public void PackOrder_WhenPaid_ShouldMoveToPacked()
    {
        var order = CreateOrderWithItem();
        order.Confirm();
        order.MarkAsPaid("PAY-1");
        order.MarkAsPacked();
        order.Status.Should().Be(Domain.Enums.OrderStatus.Packed);
    }

    [Fact]
    public void SubmitOrder_WhenEmpty_ShouldThrow()
    {
        var order = Order.Create(Guid.NewGuid());
        var act = () => order.Submit();
        act.Should().Throw<BusinessRuleViolationException>();
    }
}

public class PaymentAmountTests
{
    [Fact]
    public void CreatePayment_WithMatchingAmount_ShouldSucceed()
    {
        var total = Money.Create(150m).Value;
        var payment = Payment.Create(Guid.NewGuid(), total, total);
        payment.Amount.Amount.Should().Be(150m);
    }

    [Fact]
    public void CreatePayment_WithMismatchedAmount_ShouldThrow()
    {
        var total = Money.Create(150m).Value;
        var wrong = Money.Create(100m).Value;
        var act = () => Payment.Create(Guid.NewGuid(), wrong, total);
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*must equal order total*");
    }
}
