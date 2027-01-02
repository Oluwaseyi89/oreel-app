using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Oreel.Notifications.Application;

namespace Oreel.Api.Tests;

public class NotificationsEndpointsTests(OreelApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task New_shoppers_find_a_welcome_in_their_inbox_and_can_mark_it_read()
    {
        var shopper = await factory.SignedInAsync();

        var inbox = await (await shopper.GetAsync("/api/v1/me/notifications", Ct)).ReadJsonAsync();
        Assert.Equal(1, inbox.GetProperty("unread").GetInt32());
        var welcome = inbox.GetProperty("page").GetProperty("items")[0];
        Assert.Equal("Welcome", welcome.GetProperty("kind").GetString());

        var read = await shopper.PostAsync($"/api/v1/me/notifications/{welcome.GetProperty("id").GetGuid()}/read", null, Ct);
        Assert.Equal(HttpStatusCode.NoContent, read.StatusCode);
        Assert.Equal(0, (await (await shopper.GetAsync("/api/v1/me/notifications", Ct)).ReadJsonAsync()).GetProperty("unread").GetInt32());

        var stranger = await factory.SignedInAsync();
        Assert.Equal(HttpStatusCode.NotFound,
            (await stranger.PostAsync($"/api/v1/me/notifications/{welcome.GetProperty("id").GetGuid()}/read", null, Ct)).StatusCode);
    }

    [Fact]
    public async Task Outbox_dispatch_delivers_queued_notifications()
    {
        await factory.SignedInAsync();
        using var scope = factory.Services.CreateScope();

        var delivered = await scope.ServiceProvider.GetRequiredService<DispatchNotifications>().HandleAsync(Ct);

        Assert.True(delivered >= 1);
    }

    [Fact]
    public async Task Inbox_requires_sign_in()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/v1/me/notifications", Ct)).StatusCode);
    }
}
