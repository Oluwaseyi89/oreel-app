namespace Oreel.Notifications.Domain;

public enum NotificationKind
{
    Welcome,
    OrderPlaced,
    OrderPaid,
    OrderShipped,
    OrderDelivered,
    OrderCancelled,
    OrderRefunded,
}

public enum DeliveryStatus
{
    Pending,
    Sent,
    Failed,
}
