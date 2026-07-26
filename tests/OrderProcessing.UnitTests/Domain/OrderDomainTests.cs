using FluentAssertions;
using OrderProcessing.Domain.Entities.Inventory;
using OrderProcessing.Domain.Entities.Orders;
using OrderProcessing.Domain.Entities.Products;
using OrderProcessing.Domain.Enums;
using OrderProcessing.Domain.Exceptions;
using OrderProcessing.Domain.ValueObjects;

namespace OrderProcessing.UnitTests.Domain;

public class OrderTests
{
    private static Order CreateOrderWithItem()
    {
        var order = Order.Create(Guid.NewGuid());
        var sku = ProductSku.Create("TEST-SKU").Value;
        var price = Money.Create(100m).Value;
        order.AddItem(Guid.NewGuid(), "Test Product", sku, price, 2);
        return order;
    }

    [Fact]
    public void CreateOrder_ShouldStartInDraftStatus()
    {
        var order = Order.Create(Guid.NewGuid());
        order.Status.Should().Be(OrderStatus.Draft);
        order.Items.Should().BeEmpty();
    }

    [Fact]
    public void ConfirmOrder_WithItems_ShouldChangeStatusToConfirmed()
    {
        var order = CreateOrderWithItem();
        order.Confirm();
        order.Status.Should().Be(OrderStatus.Confirmed);
        order.ConfirmedAt.Should().NotBeNull();
    }

    [Fact]
    public void ConfirmOrder_WithoutItems_ShouldThrow()
    {
        var order = Order.Create(Guid.NewGuid());
        var act = () => order.Confirm();
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*empty*");
    }

    [Fact]
    public void PayOrder_WhenConfirmed_ShouldMarkAsPaid()
    {
        var order = CreateOrderWithItem();
        order.Confirm();
        order.MarkAsPaid("PAY-123");
        order.Status.Should().Be(OrderStatus.Paid);
    }

    [Fact]
    public void PayOrder_Twice_ShouldThrow()
    {
        var order = CreateOrderWithItem();
        order.Confirm();
        order.MarkAsPaid("PAY-123");
        var act = () => order.MarkAsPaid("PAY-456");
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*already been paid*");
    }

    [Fact]
    public void ShipOrder_WhenUnpaid_ShouldThrow()
    {
        var order = CreateOrderWithItem();
        var act = () => order.Ship("TRACK-123");
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*unpaid*");
    }

    [Fact]
    public void CancelOrder_WhenDelivered_ShouldThrow()
    {
        var order = CreateOrderWithItem();
        order.Confirm();
        order.MarkAsPaid("PAY-123");
        order.Ship("TRACK-123");
        order.Deliver();
        var act = () => order.Cancel("Changed mind");
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*delivered*");
    }

    [Fact]
    public void AddItem_ShouldRecalculateTotal()
    {
        var order = CreateOrderWithItem();
        order.TotalAmount.Amount.Should().Be(220m); // 200 + 10% tax
    }

    [Fact]
    public void ModifyPaidOrder_ShouldThrow()
    {
        var order = CreateOrderWithItem();
        order.Confirm();
        order.MarkAsPaid("PAY-123");
        var act = () => order.AddItem(Guid.NewGuid(), "Another", ProductSku.Create("SKU-2").Value, Money.Create(50m).Value, 1);
        act.Should().Throw<BusinessRuleViolationException>();
    }
}

public class InventoryTests
{
    [Fact]
    public void ReserveStock_WithinAvailable_ShouldSucceed()
    {
        var inventory = InventoryItem.Create(Guid.NewGuid(), 100);
        inventory.Reserve(30, Guid.NewGuid());
        inventory.QuantityReserved.Should().Be(30);
        inventory.AvailableQuantity.Should().Be(70);
    }

    [Fact]
    public void ReserveStock_ExceedingAvailable_ShouldThrow()
    {
        var inventory = InventoryItem.Create(Guid.NewGuid(), 10);
        var act = () => inventory.Reserve(15, Guid.NewGuid());
        act.Should().Throw<BusinessRuleViolationException>().WithMessage("*Available*");
    }

    [Fact]
    public void AdjustStock_BelowReserved_ShouldThrow()
    {
        var inventory = InventoryItem.Create(Guid.NewGuid(), 100);
        inventory.Reserve(50, Guid.NewGuid());
        var act = () => inventory.Adjust(30, "Error adjustment");
        act.Should().Throw<BusinessRuleViolationException>();
    }
}

public class ValueObjectTests
{
    [Fact]
    public void Money_CreateNegative_ShouldFail()
    {
        var result = Money.Create(-1m);
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void Email_CreateInvalid_ShouldFail()
    {
        var result = Email.Create("not-an-email");
        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void ProductSku_CreateValid_ShouldNormalize()
    {
        var result = ProductSku.Create("abc-123");
        result.IsSuccess.Should().BeTrue();
        result.Value.Value.Should().Be("ABC-123");
    }
}

public class ProductTests
{
    [Fact]
    public void ArchiveProduct_ShouldPreventOrdering()
    {
        var product = Product.Create("Test", "Desc", ProductSku.Create("TST-001").Value, Money.Create(10m).Value);
        product.CanBeOrdered().Should().BeTrue();
        product.Archive();
        product.CanBeOrdered().Should().BeFalse();
    }

    [Fact]
    public void UpdateArchivedProduct_ShouldThrow()
    {
        var product = Product.Create("Test", "Desc", ProductSku.Create("TST-002").Value, Money.Create(10m).Value);
        product.Archive();
        var act = () => product.Update("New", "Desc", Money.Create(20m).Value);
        act.Should().Throw<BusinessRuleViolationException>();
    }
}
