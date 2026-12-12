namespace Oreel.Orders.Domain;

/// <summary>Order lifecycle. Names are part of the API contract with the web app.</summary>
public enum OrderStatus
{
    Pending,
    PaymentProcessing,
    Paid,
    Fulfilling,
    Shipped,
    Delivered,
    Cancelled,
    Refunded,
}
