using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Net.Http.Headers;

namespace Oreel.Api.Tests;

public class IdentityEndpointsTests(OreelApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static object NewAccount() => new { email = $"u-{Guid.NewGuid():N}@oreel.test", password = "s3cret-pass", displayName = "Temi B" };

    /// <summary>A client without a cookie jar, so tests can inspect and replay Set-Cookie headers by hand.</summary>
    private HttpClient RawClient()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        client.DefaultRequestHeaders.Add("X-Oreel-Csrf", "1");
        return client;
    }

    private static Dictionary<string, SetCookieHeaderValue> Cookies(HttpResponseMessage response) =>
        SetCookieHeaderValue.ParseList(response.Headers.TryGetValues("Set-Cookie", out var values) ? values.ToList() : [])
            .ToDictionary(c => c.Name.Value!);

    private static HttpRequestMessage WithCookie(HttpMethod method, string url, SetCookieHeaderValue cookie) =>
        new(method, url) { Headers = { { "Cookie", $"{cookie.Name}={cookie.Value}" }, { "X-Oreel-Csrf", "1" } } };

    [Fact]
    public async Task Register_sets_http_only_session_cookies_and_never_returns_tokens()
    {
        var response = await RawClient().PostAsJsonAsync("/api/v1/auth/register", NewAccount(), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.ReadJsonAsync();
        Assert.False(body.TryGetProperty("accessToken", out _));
        Assert.False(body.TryGetProperty("refreshToken", out _));
        Assert.Equal("USD", body.GetProperty("user").GetProperty("preferredCurrency").GetString());

        var cookies = Cookies(response);
        foreach (var name in new[] { "oreel_at", "oreel_rt" })
        {
            var cookie = cookies[name];
            Assert.True(cookie.HttpOnly, $"{name} is HttpOnly");
            Assert.True(cookie.Secure, $"{name} is Secure");
            Assert.Equal(SameSiteMode.Strict, cookie.SameSite);
            Assert.NotNull(cookie.Expires);
        }

        Assert.Equal("/api", cookies["oreel_at"].Path.Value);
        Assert.Equal("/api/v1/auth", cookies["oreel_rt"].Path.Value);
    }

    [Fact]
    public async Task The_session_cookie_authenticates_requests()
    {
        var client = factory.BrowserClient();
        await client.PostAsJsonAsync("/api/v1/auth/register", NewAccount(), Ct);

        var me = await client.GetAsync("/api/v1/me", Ct);

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal("Temi B", (await me.ReadJsonAsync()).GetProperty("displayName").GetString());
    }

    [Fact]
    public async Task Weak_password_is_a_400_with_code()
    {
        var response = await factory.BrowserClient().PostAsJsonAsync("/api/v1/auth/register",
            new { email = "weak@oreel.test", password = "short", displayName = "Weak" }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("identity.password_weak", (await response.ReadJsonAsync()).ProblemCode());
    }

    [Fact]
    public async Task Wrong_password_is_a_401()
    {
        var client = factory.BrowserClient();
        var account = new { email = $"u-{Guid.NewGuid():N}@oreel.test", password = "s3cret-pass", displayName = "Temi" };
        await client.PostAsJsonAsync("/api/v1/auth/register", account, Ct);

        var response = await client.PostAsJsonAsync("/api/v1/auth/login", new { account.email, password = "wrong-pass1" }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("identity.credentials_invalid", (await response.ReadJsonAsync()).ProblemCode());
    }

    [Fact]
    public async Task Refresh_rotates_the_cookie_and_a_replayed_cookie_is_rejected()
    {
        var client = RawClient();
        var first = Cookies(await client.PostAsJsonAsync("/api/v1/auth/register", NewAccount(), Ct))["oreel_rt"];

        var refreshed = await client.SendAsync(WithCookie(HttpMethod.Post, "/api/v1/auth/refresh", first), Ct);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var second = Cookies(refreshed)["oreel_rt"];
        Assert.NotEqual(first.Value, second.Value);
        Assert.True((await refreshed.ReadJsonAsync()).TryGetProperty("user", out _));

        // Replaying the rotated cookie looks like theft: rejected, and the whole family is revoked.
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(WithCookie(HttpMethod.Post, "/api/v1/auth/refresh", first), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(WithCookie(HttpMethod.Post, "/api/v1/auth/refresh", second), Ct)).StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_and_clears_the_cookies()
    {
        var client = RawClient();
        var refresh = Cookies(await client.PostAsJsonAsync("/api/v1/auth/register", NewAccount(), Ct))["oreel_rt"];

        var logout = await client.SendAsync(WithCookie(HttpMethod.Post, "/api/v1/auth/logout", refresh), Ct);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        var cleared = Cookies(logout);
        Assert.True(cleared["oreel_at"].Expires < DateTimeOffset.UtcNow);
        Assert.True(cleared["oreel_rt"].Expires < DateTimeOffset.UtcNow);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(WithCookie(HttpMethod.Post, "/api/v1/auth/refresh", refresh), Ct)).StatusCode);
    }

    [Fact]
    public async Task Refresh_without_a_cookie_is_a_401()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.BrowserClient().PostAsync("/api/v1/auth/refresh", null, Ct)).StatusCode);
    }

    [Fact]
    public async Task Cookie_authenticated_writes_need_the_csrf_header()
    {
        var client = factory.BrowserClient();
        await client.PostAsJsonAsync("/api/v1/auth/register", NewAccount(), Ct);
        client.DefaultRequestHeaders.Remove("X-Oreel-Csrf");

        var forged = await client.PatchAsJsonAsync("/api/v1/me", new { preferredCurrency = "NGN" }, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, forged.StatusCode);
        Assert.Equal("security.csrf_header_missing", (await forged.ReadJsonAsync()).ProblemCode());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/me", Ct)).StatusCode);
    }

    [Fact]
    public async Task Me_requires_a_session()
    {
        var response = await factory.CreateClient().GetAsync("/api/v1/me", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Me_reads_and_updates_the_profile()
    {
        var client = await factory.SignedInAsync(displayName: "Kemi");

        var me = await (await client.GetAsync("/api/v1/me", Ct)).ReadJsonAsync();
        Assert.Equal("Kemi", me.GetProperty("displayName").GetString());

        var updated = await client.PatchAsJsonAsync("/api/v1/me", new { preferredCurrency = "NGN" }, Ct);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal("NGN", (await updated.ReadJsonAsync()).GetProperty("preferredCurrency").GetString());
    }
}
