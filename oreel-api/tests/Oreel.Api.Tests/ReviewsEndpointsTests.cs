using System.Net;
using System.Net.Http.Json;

namespace Oreel.Api.Tests;

public class ReviewsEndpointsTests(OreelApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static object Review(int rating) => new { rating, title = "Signature scent", body = "Warm amber that lasts from morning to night." };

    /// <summary>Buys one unit, pays in the sandbox, and has the admin deliver it.</summary>
    private async Task<(HttpClient Shopper, string Slug)> DeliveredPurchaseAsync(string displayName)
    {
        var admin = await factory.AdminAsync();
        var (slug, variants) = await admin.CreateProductAsync("makeup", ("One size", 4500, 5));
        var shopper = await factory.SignedInAsync(displayName: displayName);
        var cartId = (await (await shopper.PostAsync("/api/v1/carts", null, Ct)).ReadJsonAsync()).GetProperty("id").GetGuid();
        (await shopper.PutAsJsonAsync($"/api/v1/carts/{cartId}/lines/{variants["One size"]}", new { quantity = 1 }, Ct)).EnsureSuccessStatusCode();
        var checkout = await (await shopper.PostAsJsonAsync("/api/v1/checkout", new
        {
            cartId,
            shippingAddress = new { fullName = displayName, phone = "+2348000000000", line1 = "1 Marina", city = "Lagos", country = "NG" },
            currency = "NGN",
            paymentMethod = "card",
        }, Ct)).ReadJsonAsync();
        var number = checkout.GetProperty("order").GetProperty("number").GetString();
        (await shopper.PostAsync($"/api/v1/payments/sandbox/{checkout.GetProperty("payment").GetProperty("reference").GetString()}/Succeeded", null, Ct)).EnsureSuccessStatusCode();
        foreach (var step in new[] { "fulfil", "deliver" })
        {
            if (step == "deliver")
            {
                (await admin.PostAsJsonAsync($"/api/v1/admin/orders/{number}/ship", new { carrier = "GIG", trackingNumber = "T1" }, Ct)).EnsureSuccessStatusCode();
            }

            (await admin.PostAsync($"/api/v1/admin/orders/{number}/{step}", null, Ct)).EnsureSuccessStatusCode();
        }

        return (shopper, slug);
    }

    [Fact]
    public async Task Verified_buyers_review_and_the_rating_updates()
    {
        var (shopper, slug) = await DeliveredPurchaseAsync($"Ada Obi{Guid.NewGuid():N}"[..12]);

        var created = await shopper.PostAsJsonAsync($"/api/v1/catalog/products/{slug}/reviews", Review(4), Ct);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var review = await created.ReadJsonAsync();
        Assert.True(review.GetProperty("verifiedPurchase").GetBoolean());
        Assert.StartsWith("Ada O", review.GetProperty("author").GetString());

        var product = await (await shopper.GetAsync($"/api/v1/catalog/products/{slug}", Ct)).ReadJsonAsync();
        Assert.Equal(4, product.GetProperty("rating").GetDouble());
        Assert.Equal(1, product.GetProperty("reviewCount").GetInt32());

        var list = await (await factory.CreateClient().GetAsync($"/api/v1/catalog/products/{slug}/reviews", Ct)).ReadJsonAsync();
        Assert.Equal(1, list.GetProperty("totalCount").GetInt32());

        var again = await shopper.PostAsJsonAsync($"/api/v1/catalog/products/{slug}/reviews", Review(1), Ct);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
    }

    [Fact]
    public async Task Shoppers_who_have_not_received_it_cannot_review()
    {
        var admin = await factory.AdminAsync();
        var (slug, _) = await admin.CreateProductAsync("makeup", ("One size", 4500, 5));
        var shopper = await factory.SignedInAsync();

        var response = await shopper.PostAsJsonAsync($"/api/v1/catalog/products/{slug}/reviews", Review(5), Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await factory.CreateClient().PostAsJsonAsync($"/api/v1/catalog/products/{slug}/reviews", Review(5), Ct)).StatusCode);
    }
}
