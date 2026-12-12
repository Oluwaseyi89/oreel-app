using Oreel.Notifications.Application;
using Oreel.Notifications.Domain;

namespace Oreel.Notifications.Tests;

public class DispatchTests
{
    private readonly InMemoryNotificationStore _store = new();
    private readonly RecordingSender _sender = new();
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private DispatchNotifications Dispatcher => new(_store, _store, _sender, _clock);

    private Notification Queue()
    {
        var n = Notification.Create(new NewNotification(Guid.CreateVersion7(), "a@oreel.test", NotificationKind.OrderPaid, "Paid", "Body", null, _clock.UtcNow));
        _store.Add(n);
        return n;
    }

    [Fact]
    public async Task Due_notifications_are_sent_once()
    {
        var n = Queue();

        Assert.Equal(1, await Dispatcher.HandleAsync(Ct));
        Assert.Equal(0, await Dispatcher.HandleAsync(Ct));

        Assert.Equal([n], _sender.Sent);
        Assert.Equal(DeliveryStatus.Sent, n.Delivery);
    }

    [Fact]
    public async Task Failures_are_retried_later_not_lost()
    {
        var n = Queue();
        _sender.Fail = true;

        Assert.Equal(0, await Dispatcher.HandleAsync(Ct));
        Assert.Equal(1, n.Attempts);

        _sender.Fail = false;
        Assert.Equal(0, await Dispatcher.HandleAsync(Ct));
        _clock.UtcNow = _clock.UtcNow.AddMinutes(1);
        Assert.Equal(1, await Dispatcher.HandleAsync(Ct));
    }
}
