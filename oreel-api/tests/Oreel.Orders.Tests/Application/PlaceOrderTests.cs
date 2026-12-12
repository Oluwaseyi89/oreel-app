using Oreel.Orders.Application;
using Oreel.Orders.Domain;
using Oreel.Payments.Contracts;

namespace Oreel.Orders.Tests.Application;

public class PlaceOrderTests
{
    private readonly OrdersHarness _h = new();
    private readonly CheckoutCustomer _ada = new(Guid.CreateVersion7(), "ada@oreel.test");
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<Guid> CartWithAsync(params (Oreel.Catalog.Contracts.VariantSnapshot Variant, int Qty)[] lines)
    {
        var cart = await _h.Carts.MineAsync(_ada.UserId, Ct);
        foreach (var (variant, qty) in lines)
        {
            await _h.Carts.SetLineAsync(cart.Id, _ada.UserId, variant.VariantId, qty, Ct);
        }

        return cart.Id;
    }

    private CheckoutCommand Command(Guid cartId, string currency = "NGN", ShippingAddress? address = null) =>
        new(cartId, address ?? OrdersHarness.Lagos, currency, PaymentMethod.Card);

    [Fact]
    public async Task Checkout_reserves_stock_starts_payment_and_empties_the_bag()
    {
        var dress = _h.Catalog.Add(32000);
        var cartId = await CartWithAsync((dress, 2));

        var result = await _h.Checkout.HandleAsync(_ada, Command(cartId), Ct);

        Assert.True(result.IsSuccess);
        var order = Assert.Single(_h.Store.Orders);
        Assert.Equal(OrderStatus.PaymentProcessing, order.Status);
        Assert.Equal(64000, order.TotalCents);
        Assert.Equal(2, Assert.Single(_h.Inventory.Reserved[order.Id]).Quantity);
        var payment = Assert.Single(_h.Payments.Started);
        Assert.Equal(64000L * 1550, payment.AmountMinor);
        Assert.Equal("NGN", payment.Currency);
        Assert.Equal("https://pay.test/x", result.Value.Payment.RedirectUrl);
        Assert.Equal("PaymentProcessing", result.Value.Order.Status);
        Assert.Empty(_h.Store.Carts.Single(c => c.Id == cartId).Lines);
    }

    [Fact]
    public async Task Order_lines_snapshot_catalog_data_and_return_windows()
    {
        var wig = _h.Catalog.Add(42000, department: "hair");
        var cartId = await CartWithAsync((wig, 1));

        await _h.Checkout.HandleAsync(_ada, Command(cartId), Ct);

        var line = _h.Store.Orders.Single().Lines.Single();
        Assert.Equal("hair", line.Department);
        Assert.Equal(14, line.ReturnWindowDays);
        Assert.Equal(42000, line.UnitPriceCents);
    }

    [Fact]
    public async Task Empty_bag_cannot_check_out()
    {
        var cartId = await CartWithAsync();

        Assert.Equal("orders.cart.empty", (await _h.Checkout.HandleAsync(_ada, Command(cartId), Ct)).Error.Code);
    }

    [Fact]
    public async Task Out_of_stock_stops_checkout_before_anything_is_saved()
    {
        var dress = _h.Catalog.Add(32000);
        var cartId = await CartWithAsync((dress, 1));
        _h.Inventory.NextReservation = Oreel.SharedKernel.Error.Conflict("catalog.inventory.insufficient", "Not enough stock.");

        var result = await _h.Checkout.HandleAsync(_ada, Command(cartId), Ct);

        Assert.Equal("catalog.inventory.insufficient", result.Error.Code);
        Assert.Empty(_h.Store.Orders);
        Assert.Empty(_h.Payments.Started);
    }

    [Fact]
    public async Task Fragrance_only_ships_to_allowed_countries()
    {
        var oud = _h.Catalog.Add(18500, hazmat: true);
        var cartId = await CartWithAsync((oud, 1));
        var accra = OrdersHarness.Lagos with { City = "Accra", Region = null, Country = "GH" };

        var result = await _h.Checkout.HandleAsync(_ada, Command(cartId, address: accra), Ct);

        Assert.Equal("orders.shipping.hazmat_restricted", result.Error.Code);
    }

    [Fact]
    public async Task Unsupported_currency_is_rejected()
    {
        var cartId = await CartWithAsync((_h.Catalog.Add(1000), 1));

        Assert.Equal("orders.currency_unsupported", (await _h.Checkout.HandleAsync(_ada, Command(cartId, "JPY"), Ct)).Error.Code);
    }

    [Fact]
    public async Task Invalid_address_is_rejected()
    {
        var cartId = await CartWithAsync((_h.Catalog.Add(1000), 1));

        var result = await _h.Checkout.HandleAsync(_ada, Command(cartId, address: OrdersHarness.Lagos with { Country = "Nigeria" }), Ct);

        Assert.Equal("orders.address.invalid", result.Error.Code);
    }

    [Fact]
    public async Task Failed_payment_start_cancels_the_order_and_frees_stock()
    {
        var cartId = await CartWithAsync((_h.Catalog.Add(1000), 1));
        _h.Payments.FailStart = true;

        var result = await _h.Checkout.HandleAsync(_ada, Command(cartId), Ct);

        Assert.Equal("payments.provider_unavailable", result.Error.Code);
        var order = Assert.Single(_h.Store.Orders);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Contains(order.Id, _h.Inventory.Released);
        Assert.NotEmpty(_h.Store.Carts.Single(c => c.Id == cartId).Lines);
    }
}
