using Oreel.Identity.Contracts;
using Oreel.Notifications.Application;
using Oreel.Notifications.Domain;
using Oreel.Orders.Contracts;

namespace Oreel.Notifications.Tests;

public class HandlerTests
{
    private readonly InMemoryNotificationStore _store = new();
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
    private NotificationHandlers Handlers => new(_store, _store, _clock);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task New_shoppers_are_welcomed()
    {
        await Handlers.HandleAsync(new UserRegistered(Guid.CreateVersion7(), "ada@oreel.test", "Ada Obi"), Ct);

        var n = Assert.Single(_store.Items);
        Assert.Equal(NotificationKind.Welcome, n.Kind);
        Assert.Contains("Ada", n.Body);
    }

    [Fact]
    public async Task Placed_orders_are_confirmed_with_a_link()
    {
        await Handlers.HandleAsync(new OrderPlaced(Guid.CreateVersion7(), "OR7K3M9QXT", Guid.CreateVersion7(), "ada@oreel.test", 25500, "NGN", 39525000), Ct);

        var n = Assert.Single(_store.Items);
        Assert.Equal(NotificationKind.OrderPlaced, n.Kind);
        Assert.Contains("OR7K3M9QXT", n.Subject);
        Assert.Equal("/orders/OR7K3M9QXT", n.Link);
    }

    [Theory]
    [InlineData("Paid", NotificationKind.OrderPaid)]
    [InlineData("Shipped", NotificationKind.OrderShipped)]
    [InlineData("Delivered", NotificationKind.OrderDelivered)]
    [InlineData("Cancelled", NotificationKind.OrderCancelled)]
    [InlineData("Refunded", NotificationKind.OrderRefunded)]
    public async Task Shopper_facing_status_changes_notify(string status, NotificationKind kind)
    {
        await Handlers.HandleAsync(new OrderStatusChanged(Guid.CreateVersion7(), "OR1", Guid.CreateVersion7(), "ada@oreel.test", status, null), Ct);

        Assert.Equal(kind, Assert.Single(_store.Items).Kind);
    }

    [Theory]
    [InlineData("PaymentProcessing")]
    [InlineData("Fulfilling")]
    public async Task Internal_steps_stay_quiet(string status)
    {
        await Handlers.HandleAsync(new OrderStatusChanged(Guid.CreateVersion7(), "OR1", Guid.CreateVersion7(), "ada@oreel.test", status, null), Ct);

        Assert.Empty(_store.Items);
    }
}
