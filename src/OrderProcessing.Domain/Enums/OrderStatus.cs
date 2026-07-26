namespace OrderProcessing.Domain.Enums;

public enum OrderStatus
{
    Draft = 1,
    Pending = 2,
    Confirmed = 3,
    Paid = 4,
    Packed = 5,
    Shipped = 6,
    Delivered = 7,
    Cancelled = 8,
    Refunded = 9
}
