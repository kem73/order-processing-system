using FluentAssertions;
using OrderProcessing.Domain.Entities.Orders;
using OrderProcessing.Domain.Exceptions;
using OrderProcessing.Domain.ValueObjects;

namespace OrderProcessing.UnitTests.Domain;

public class OrderPaymentRulesTests
{
    [Fact]
    public void MarkAsPaid_FromPending_ShouldThrow()
    {
        var order = Order.Create(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), "Item", ProductSku.Create("SKU-1").Value, Money.Create(100m).Value, 1);
        order.Submit();

        var act = () => order.MarkAsPaid("PAY-1");

        act.Should().Throw<BusinessRuleViolationException>()
            .Which.Code.Should().Be("Order.InvalidStatus");
    }

    [Fact]
    public void MarkAsPaid_FromConfirmed_ShouldSucceed()
    {
        var order = Order.Create(Guid.NewGuid());
        order.AddItem(Guid.NewGuid(), "Item", ProductSku.Create("SKU-1").Value, Money.Create(100m).Value, 1);
        order.Confirm();

        order.MarkAsPaid("PAY-1");

        order.Status.Should().Be(Domain.Enums.OrderStatus.Paid);
    }
}
