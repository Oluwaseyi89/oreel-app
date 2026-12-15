using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Oreel.Common.Security;

namespace Oreel.BuildingBlocks.Tests;

public class CsrfHeaderMiddlewareTests
{
    private static async Task<(bool NextCalled, int Status)> RunAsync(string method, string? cookie, bool withHeader)
    {
        var context = new DefaultHttpContext { RequestServices = new ServiceCollection().AddLogging().AddProblemDetails().BuildServiceProvider() };
        context.Request.Method = method;
        if (cookie is not null)
        {
            context.Request.Headers.Cookie = $"{cookie}=value";
        }

        if (withHeader)
        {
            context.Request.Headers[OreelCookies.CsrfHeader] = "1";
        }

        context.Response.Body = new MemoryStream();
        var nextCalled = false;
        await new CsrfHeaderMiddleware(_ =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        }).InvokeAsync(context);
        return (nextCalled, context.Response.StatusCode);
    }

    [Theory]
    [InlineData("POST", OreelCookies.AccessToken)]
    [InlineData("PUT", OreelCookies.AccessToken)]
    [InlineData("PATCH", OreelCookies.RefreshToken)]
    [InlineData("DELETE", OreelCookies.AccessToken)]
    public async Task Cookie_authenticated_writes_without_the_header_are_forbidden(string method, string cookie)
    {
        var (nextCalled, status) = await RunAsync(method, cookie, withHeader: false);

        Assert.False(nextCalled);
        Assert.Equal(StatusCodes.Status403Forbidden, status);
    }

    [Theory]
    [InlineData("GET", OreelCookies.AccessToken, false)]
    [InlineData("POST", null, false)]
    [InlineData("POST", OreelCookies.AccessToken, true)]
    [InlineData("POST", "unrelated", false)]
    public async Task Safe_methods_cookieless_requests_and_headed_requests_pass(string method, string? cookie, bool withHeader)
    {
        var (nextCalled, _) = await RunAsync(method, cookie, withHeader);

        Assert.True(nextCalled);
    }
}
