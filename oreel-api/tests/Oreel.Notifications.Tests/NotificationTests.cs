using Oreel.Notifications.Domain;

namespace Oreel.Notifications.Tests;

public class NotificationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static Notification New() =>
        Notification.Create(new NewNotification(Guid.CreateVersion7(), "ada@oreel.test", NotificationKind.OrderShipped, "Your order is on its way", "Body", "/orders/OR1", Now));

    [Fact]
    public void New_notifications_are_due_immediately()
    {
        var n = New();

        Assert.Equal(DeliveryStatus.Pending, n.Delivery);
        Assert.Equal(Now, n.NextAttemptAt);
        Assert.False(n.IsRead);
    }

    [Fact]
    public void Failed_deliveries_back_off_exponentially_then_give_up()
    {
        var n = New();

        n.DeliveryFailed("smtp down", Now);
        Assert.Equal(Now.AddMinutes(1), n.NextAttemptAt);
        n.DeliveryFailed("smtp down", Now);
        Assert.Equal(Now.AddMinutes(2), n.NextAttemptAt);
        n.DeliveryFailed("smtp down", Now);
        Assert.Equal(Now.AddMinutes(4), n.NextAttemptAt);

        for (var i = 3; i < Notification.MaxAttempts; i++)
        {
            n.DeliveryFailed("smtp down", Now);
        }

        Assert.Equal(DeliveryStatus.Failed, n.Delivery);
        Assert.Null(n.NextAttemptAt);
        Assert.Equal("smtp down", n.LastError);
    }

    [Fact]
    public void Delivered_and_read_are_tracked_separately()
    {
        var n = New();

        n.Delivered(Now);
        n.MarkRead(Now.AddHours(1));

        Assert.Equal(DeliveryStatus.Sent, n.Delivery);
        Assert.Null(n.NextAttemptAt);
        Assert.Equal(Now.AddHours(1), n.ReadAt);
    }
}
