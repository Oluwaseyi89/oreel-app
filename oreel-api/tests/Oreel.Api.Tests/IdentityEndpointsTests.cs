using System.Net;
using System.Net.Http.Json;

namespace Oreel.Api.Tests;

public class IdentityEndpointsTests(OreelApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static object NewAccount() => new { email = $"u-{Guid.NewGuid():N}@oreel.test", password = "s3cret-pass", displayName = "Temi B" };

    [Fact]
    public async Task Register_returns_tokens_and_profile()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register", NewAccount(), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.False(string.IsNullOrEmpty(body.GetProperty("accessToken").GetString()));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("refreshToken").GetString()));
        Assert.Equal("USD", body.GetProperty("user").GetProperty("preferredCurrency").GetString());
    }

    [Fact]
    public async Task Weak_password_is_a_400_with_code()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/register",
            new { email = "weak@oreel.test", password = "short", displayName = "Weak" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("identity.password_weak", (await response.ReadJsonAsync()).ProblemCode());
    }

    [Fact]
    public async Task Wrong_password_is_a_401()
    {
        var client = factory.CreateClient();
        var account = new { email = $"u-{Guid.NewGuid():N}@oreel.test", password = "s3cret-pass", displayName = "Temi" };
        await client.PostAsJsonAsync("/api/auth/register", account, Ct);

        var response = await client.PostAsJsonAsync("/api/auth/login", new { account.email, password = "wrong-pass1" }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("identity.credentials_invalid", (await response.ReadJsonAsync()).ProblemCode());
    }

    [Fact]
    public async Task Refresh_rotates_and_logout_ends_the_session()
    {
        var client = factory.CreateClient();
        var registered = await (await client.PostAsJsonAsync("/api/auth/register", NewAccount(), Ct)).ReadJsonAsync();
        var first = registered.GetProperty("refreshToken").GetString();

        var refreshed = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = first }, Ct);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var second = (await refreshed.ReadJsonAsync()).GetProperty("refreshToken").GetString();

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = second }, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = second }, Ct)).StatusCode);
    }

    [Fact]
    public async Task Me_requires_a_token()
    {
        var response = await factory.CreateClient().GetAsync("/api/me", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_reads_and_updates_the_profile()
    {
        var client = await factory.SignedInAsync(displayName: "Kemi");

        var me = await (await client.GetAsync("/api/me", Ct)).ReadJsonAsync();
        Assert.Equal("Kemi", me.GetProperty("displayName").GetString());

        var updated = await client.PatchAsJsonAsync("/api/me", new { preferredCurrency = "NGN" }, Ct);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("NGN", (await updated.ReadJsonAsync()).GetProperty("preferredCurrency").GetString());
    }
}
