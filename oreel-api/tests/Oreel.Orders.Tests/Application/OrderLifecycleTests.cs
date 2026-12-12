using Oreel.Orders.Application;
using Oreel.Orders.Domain;
using Oreel.Payments.Contracts;

namespace Oreel.Orders.Tests.Application;

public class OrderLifecycleTests
{
    private readonly OrdersHarness _h = new();
    private readonly CheckoutCustomer _ada = new(Guid.CreateVersion7(), "ada@oreel.test");
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Order> PlacedAsync()
    {
        var cart = await _h.Carts.MineAsync(_ada.UserId, Ct);
        await _h.Carts.SetLineAsync(cart.Id, _ada.UserId, _h.Catalog.Add(32000).VariantId, 1, Ct);
        await _h.Checkout.HandleAsync(_ada, new CheckoutCommand(cart.Id, OrdersHarness.Lagos, "USD", PaymentMethod.Card), Ct);
        return _h.Store.Orders.Last();
    }

    private async Task<Order> PaidAsync()
    {
        var order = await PlacedAsync();
        await _h.PaymentOutcomes.HandleAsync(new PaymentSucceeded(Guid.CreateVersion7(), order.Id), Ct);
        return order;
    }

    [Fact]
    public async Task Successful_payment_marks_paid_and_commits_stock_once()
    {
        var order = await PlacedAsync();
        var evt = new PaymentSucceeded(Guid.CreateVersion7(), order.Id);

        await _h.PaymentOutcomes.HandleAsync(evt, Ct);
        await _h.PaymentOutcomes.HandleAsync(evt, Ct);

        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Contains(order.Id, _h.Inventory.Committed);
    }

    [Fact]
    public async Task Failed_payment_cancels_and_releases_stock()
    {
        var order = await PlacedAsync();

        await _h.PaymentOutcomes.HandleAsync(new PaymentFailed(Guid.CreateVersion7(), order.Id, "card declined"), Ct);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Contains(order.Id, _h.Inventory.Released);
    }

    [Fact]
    public async Task Admin_fulfils_ships_and_delivers()
    {
        var order = await PaidAsync();

        Assert.True((await _h.Lifecycle.StartFulfilmentAsync(order.Number, Ct)).IsSuccess);
        Assert.True((await _h.Lifecycle.ShipAsync(order.Number, "DHL", "JD0001", Ct)).IsSuccess);
        var delivered = await _h.Lifecycle.DeliverAsync(order.Number, Ct);

        Assert.Equal("Delivered", delivered.Value.Status);
        Assert.Equal("JD0001", delivered.Value.TrackingNumber);
        Assert.Equal(_h.Clock.UtcNow.AddDays(30), delivered.Value.Lines.Single().ReturnableUntil);
    }

    [Fact]
    public async Task Shopper_can_cancel_an_unpaid_order_which_frees_stock()
    {
        var order = await PlacedAsync();

        var result = await _h.Lifecycle.CancelByShopperAsync(order.Number, _ada.UserId, Ct);

        Assert.Equal("Cancelled", result.Value.Status);
        Assert.Contains(order.Id, _h.Inventory.Released);
    }

    [Fact]
    public async Task Shopper_cannot_cancel_a_paid_order()
    {
        var order = await PaidAsync();

        Assert.Equal("orders.order.cannot_cancel", (await _h.Lifecycle.CancelByShopperAsync(order.Number, _ada.UserId, Ct)).Error.Code);
    }

    [Fact]
    public async Task Shopper_cannot_touch_someone_elses_order()
    {
        var order = await PlacedAsync();

        Assert.Equal("orders.order.not_found", (await _h.Lifecycle.CancelByShopperAsync(order.Number, Guid.CreateVersion7(), Ct)).Error.Code);
        Assert.Equal("orders.order.not_found", (await _h.Queries.GetForUserAsync(order.Number, Guid.CreateVersion7(), Ct)).Error.Code);
    }

    [Fact]
    public async Task Refund_goes_through_payments_then_marks_the_order()
    {
        var order = await PaidAsync();

        var result = await _h.Lifecycle.RefundAsync(order.Number, Ct);

        Assert.Equal("Refunded", result.Value.Status);
        Assert.Contains(order.Id, _h.Payments.Refunded);
    }

    [Fact]
    public async Task Orders_awaiting_payment_too_long_expire_and_release_stock()
    {
        var stale = await PlacedAsync();
        _h.Clock.UtcNow = _h.Clock.UtcNow.AddMinutes(_h.Orders.PaymentWindowMinutes + 1);
        var fresh = await PlacedAsync();

        var expired = await _h.Expiry.HandleAsync(Ct);

        Assert.Equal(1, expired);
        Assert.Equal(OrderStatus.Cancelled, stale.Status);
        Assert.Equal(OrderStatus.PaymentProcessing, fresh.Status);
        Assert.Contains(stale.Id, _h.Inventory.Released);
    }

    [Fact]
    public async Task Shoppers_list_only_their_own_orders_newest_first()
    {
        var first = await PlacedAsync();
        _h.Clock.UtcNow = _h.Clock.UtcNow.AddMinutes(1);
        var second = await PlacedAsync();

        var page = await _h.Queries.ListForUserAsync(_ada.UserId, Oreel.Common.Paging.PageRequest.Create(1, 10), Ct);

        Assert.Equal([second.Number, first.Number], page.Items.Select(o => o.Number));
        Assert.Empty((await _h.Queries.ListForUserAsync(Guid.CreateVersion7(), Oreel.Common.Paging.PageRequest.Create(1, 10), Ct)).Items);
    }
}
