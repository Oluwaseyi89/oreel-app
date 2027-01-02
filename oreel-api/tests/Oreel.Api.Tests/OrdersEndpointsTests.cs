using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Oreel.Api.Tests;

public class OrdersEndpointsTests(OreelApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static object Address(string country = "NG") => new
    {
        fullName = "Ada Obi",
        phone = "+2348000000000",
        line1 = "12 Admiralty Way",
        city = "Lagos",
        region = "Lagos",
        country,
    };

    private async Task<(HttpClient Shopper, Guid CartId, string Slug, Guid VariantId)> BagWithAsync(int quantity, int stock = 5, string category = "makeup")
    {
        var admin = await factory.AdminAsync();
        var (slug, variants) = await admin.CreateProductAsync(category, ("One size", 12000, stock));
        var shopper = await factory.SignedInAsync();
        var cart = await (await shopper.PostAsync("/api/v1/carts", null, Ct)).ReadJsonAsync();
        var cartId = cart.GetProperty("id").GetGuid();
        (await shopper.PutAsJsonAsync($"/api/v1/carts/{cartId}/lines/{variants["One size"]}", new { quantity }, Ct)).EnsureSuccessStatusCode();
        return (shopper, cartId, slug, variants["One size"]);
    }

    private static async Task<JsonElement> CheckoutAsync(HttpClient shopper, Guid cartId, string currency = "NGN", string country = "NG")
    {
        var response = await shopper.PostAsJsonAsync("/api/v1/checkout", new { cartId, shippingAddress = Address(country), currency, paymentMethod = "card" }, Ct);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.ReadJsonAsync();
    }

    private static async Task<bool> InStockAsync(HttpClient client, string slug)
    {
        var product = await (await client.GetAsync($"/api/v1/catalog/products/{slug}", Ct)).ReadJsonAsync();
        return product.GetProperty("variants")[0].GetProperty("inStock").GetBoolean();
    }

    [Fact]
    public async Task Guest_bag_is_priced_and_claimed_on_sign_in()
    {
        var admin = await factory.AdminAsync();
        var (_, variants) = await admin.CreateProductAsync("makeup", ("One size", 12000, 5));
        var guest = factory.CreateClient();
        var cart = await (await guest.PostAsync("/api/v1/carts", null, Ct)).ReadJsonAsync();
        var cartId = cart.GetProperty("id").GetGuid();

        var priced = await (await guest.PutAsJsonAsync($"/api/v1/carts/{cartId}/lines/{variants["One size"]}", new { quantity = 2 }, Ct)).ReadJsonAsync();
        Assert.Equal(24000, priced.GetProperty("subtotalCents").GetInt64());
        Assert.Equal(1500, priced.GetProperty("shippingCents").GetInt64());

        var shopper = await factory.SignedInAsync();
        var claimed = await (await shopper.PostAsync($"/api/v1/carts/{cartId}/claim", null, Ct)).ReadJsonAsync();
        Assert.Equal(2, claimed.GetProperty("itemCount").GetInt32());

        var mine = await (await shopper.GetAsync("/api/v1/me/cart", Ct)).ReadJsonAsync();
        Assert.Equal(cartId, mine.GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.NotFound, (await guest.GetAsync($"/api/v1/carts/{cartId}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Checkout_requires_sign_in()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/v1/checkout",
            new { cartId = Guid.NewGuid(), shippingAddress = Address(), currency = "NGN", paymentMethod = "card" }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Paid_order_commits_stock_and_moves_through_fulfilment()
    {
        var (shopper, cartId, slug, _) = await BagWithAsync(quantity: 2, stock: 2);

        var checkout = await CheckoutAsync(shopper, cartId);
        var order = checkout.GetProperty("order");
        var number = order.GetProperty("number").GetString()!;
        Assert.Equal("PaymentProcessing", order.GetProperty("status").GetString());
        Assert.Equal((24000 + 1500) * 1550L, order.GetProperty("chargeTotalMinor").GetInt64());
        Assert.Equal("sandbox", checkout.GetProperty("payment").GetProperty("provider").GetString());
        Assert.False(await InStockAsync(shopper, slug));
        Assert.Equal(0, (await (await shopper.GetAsync("/api/v1/me/cart", Ct)).ReadJsonAsync()).GetProperty("itemCount").GetInt32());

        var reference = checkout.GetProperty("payment").GetProperty("reference").GetString();
        (await shopper.PostAsync($"/api/v1/payments/sandbox/{reference}/Succeeded", null, Ct)).EnsureSuccessStatusCode();
        Assert.Equal("Paid", (await (await shopper.GetAsync($"/api/v1/orders/{number}", Ct)).ReadJsonAsync()).GetProperty("status").GetString());

        var admin = await factory.AdminAsync();
        (await admin.PostAsync($"/api/v1/admin/orders/{number}/fulfil", null, Ct)).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync($"/api/v1/admin/orders/{number}/ship", new { carrier = "GIG", trackingNumber = "GIG123" }, Ct)).EnsureSuccessStatusCode();
        (await admin.PostAsync($"/api/v1/admin/orders/{number}/deliver", null, Ct)).EnsureSuccessStatusCode();

        var delivered = await (await shopper.GetAsync($"/api/v1/orders/{number}", Ct)).ReadJsonAsync();
        Assert.Equal("Delivered", delivered.GetProperty("status").GetString());
        Assert.Equal("GIG123", delivered.GetProperty("trackingNumber").GetString());
        Assert.Equal(JsonValueKind.String, delivered.GetProperty("lines")[0].GetProperty("returnableUntil").ValueKind);
        Assert.False(await InStockAsync(shopper, slug));

        var list = await (await shopper.GetAsync("/api/v1/orders", Ct)).ReadJsonAsync();
        Assert.Equal(1, list.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Failed_payment_cancels_the_order_and_releases_stock()
    {
        var (shopper, cartId, slug, _) = await BagWithAsync(quantity: 1, stock: 1);
        var checkout = await CheckoutAsync(shopper, cartId, currency: "USD");
        Assert.False(await InStockAsync(shopper, slug));
        var number = checkout.GetProperty("order").GetProperty("number").GetString();
        var reference = checkout.GetProperty("payment").GetProperty("reference").GetString();

        (await shopper.PostAsync($"/api/v1/payments/sandbox/{reference}/Failed", null, Ct)).EnsureSuccessStatusCode();

        Assert.Equal("Cancelled", (await (await shopper.GetAsync($"/api/v1/orders/{number}", Ct)).ReadJsonAsync()).GetProperty("status").GetString());
        Assert.True(await InStockAsync(shopper, slug));
    }

    [Fact]
    public async Task Shopper_can_cancel_before_payment_completes()
    {
        var (shopper, cartId, slug, _) = await BagWithAsync(quantity: 1, stock: 1);
        var number = (await CheckoutAsync(shopper, cartId)).GetProperty("order").GetProperty("number").GetString();
        Assert.False(await InStockAsync(shopper, slug));

        var cancelled = await (await shopper.PostAsync($"/api/v1/orders/{number}/cancel", null, Ct)).ReadJsonAsync();

        Assert.Equal("Cancelled", cancelled.GetProperty("status").GetString());
        Assert.True(await InStockAsync(shopper, slug));
    }

    [Fact]
    public async Task Overselling_is_refused()
    {
        var (shopper, cartId, _, _) = await BagWithAsync(quantity: 3, stock: 2);

        var response = await shopper.PostAsJsonAsync("/api/v1/checkout", new { cartId, shippingAddress = Address(), currency = "NGN", paymentMethod = "card" }, Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Perfume_cannot_ship_to_restricted_countries()
    {
        var (shopper, cartId, _, _) = await BagWithAsync(quantity: 1, category: "perfume");

        var response = await shopper.PostAsJsonAsync("/api/v1/checkout", new { cartId, shippingAddress = Address("US"), currency = "USD", paymentMethod = "card" }, Ct);

        Assert.Equal("orders.shipping.hazmat_restricted", (await response.ReadJsonAsync()).ProblemCode());
    }

    [Fact]
    public async Task Orders_are_private_to_their_shopper()
    {
        var (shopper, cartId, _, _) = await BagWithAsync(quantity: 1);
        var number = (await CheckoutAsync(shopper, cartId)).GetProperty("order").GetProperty("number").GetString();
        var stranger = await factory.SignedInAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/v1/orders/{number}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"/api/v1/carts/{cartId}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await shopper.GetAsync("/api/v1/admin/orders", Ct)).StatusCode);
    }

    [Fact]
    public async Task Provider_webhooks_must_be_signed_and_are_idempotent()
    {
        var (shopper, cartId, _, _) = await BagWithAsync(quantity: 1);
        var checkout = await CheckoutAsync(shopper, cartId);
        var number = checkout.GetProperty("order").GetProperty("number").GetString();
        var payload = JsonSerializer.Serialize(new { eventId = "evt-1", reference = checkout.GetProperty("payment").GetProperty("reference").GetString(), outcome = "Succeeded" });
        var signature = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(OreelApiFactory.SandboxSecret), Encoding.UTF8.GetBytes(payload)));
        var anonymous = factory.CreateClient();

        HttpRequestMessage Webhook(string sig) => new(HttpMethod.Post, "/api/v1/payments/webhooks/sandbox")
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
            Headers = { { "X-Sandbox-Signature", sig } },
        };

        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.SendAsync(Webhook("00" + signature[2..]), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonymous.SendAsync(Webhook(signature), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonymous.SendAsync(Webhook(signature), Ct)).StatusCode);
        Assert.Equal("Paid", (await (await shopper.GetAsync($"/api/v1/orders/{number}", Ct)).ReadJsonAsync()).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Fx_rates_are_seeded()
    {
        var rates = await (await factory.CreateClient().GetAsync("/api/v1/fx-rates", Ct)).ReadJsonAsync();

        Assert.Contains(rates.EnumerateArray(), r => r.GetProperty("currency").GetString() == "NGN" && r.GetProperty("ratePerUsd").GetDecimal() > 0);
    }
}
