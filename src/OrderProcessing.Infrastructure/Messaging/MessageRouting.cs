namespace OrderProcessing.Infrastructure.Messaging;

public static class MessageRouting
{
    public const string Exchange = "order-processing";

    public static string GetRoutingKey(string eventType) => eventType switch
    {
        "OrderCreatedEvent" => "orders.created",
        "OrderSubmittedEvent" => "orders.submitted",
        "OrderPaidEvent" => "orders.paid",
        "OrderPackedEvent" => "orders.packed",
        "PaymentFailedEvent" => "payments.failed",
        "InventoryReservedEvent" => "inventory.reserved",
        "OrderShippedEvent" => "orders.shipped",
        "OrderDeliveredEvent" => "orders.delivered",
        _ => $"events.{eventType.ToLowerInvariant()}"
    };
}
