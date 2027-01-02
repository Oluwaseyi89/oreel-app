using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;

namespace Oreel.Api.Tests;

public class HostTests(OreelApiFactory factory)
{
    [Fact]
    public async Task Health_endpoint_reports_healthy()
    {
        var response = await factory.CreateClient().GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Web_app_origin_is_allowed_by_cors()
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/catalog/departments");
        request.Headers.Add("Origin", "http://localhost:4200");
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await factory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal("http://localhost:4200", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Unknown_routes_return_problem_details()
    {
        var response = await factory.CreateClient().GetAsync("/api/v1/catalog/products/does-not-exist", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("catalog.product.not_found", (await response.ReadJsonAsync()).ProblemCode());
    }

    [Fact]
    public async Task Behind_proxies_rate_limits_key_on_the_forwarded_client_address()
    {
        // Browser -> Vercel function (sets X-Forwarded-For) -> Render's proxy (appends) -> API.
        await using var proxied = factory.WithWebHostBuilder(builder => builder
            .UseSetting("ForwardedHeaders:Enabled", "true")
            .UseSetting("ForwardedHeaders:ForwardLimit", "2")
            .UseSetting("RateLimiting:AuthPermitsPerMinute", "1"));
        var client = proxied.CreateClient();

        async Task<HttpStatusCode> SignInFrom(string forwardedFor)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
            {
                Content = JsonContent.Create(new { email = "nobody@oreel.test", password = "wrong-pass1" }),
            };
            request.Headers.Add("X-Forwarded-For", forwardedFor);
            return (await client.SendAsync(request, TestContext.Current.CancellationToken)).StatusCode;
        }

        Assert.NotEqual(HttpStatusCode.TooManyRequests, await SignInFrom("203.0.113.1, 10.0.0.1"));
        Assert.NotEqual(HttpStatusCode.TooManyRequests, await SignInFrom("203.0.113.2, 10.0.0.1"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await SignInFrom("203.0.113.1, 10.0.0.1"));
    }

    [Fact]
    public async Task Responses_report_the_supported_api_versions()
    {
        var response = await factory.CreateClient().GetAsync("/api/v1/catalog/departments", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("1.0", response.Headers.GetValues("api-supported-versions").Single());
    }

    [Fact]
    public async Task Unsupported_api_versions_are_not_found()
    {
        // The version is part of the URL, so an unknown version is an unknown resource.
        var response = await factory.CreateClient().GetAsync("/api/v2/catalog/departments", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Unversioned_api_paths_are_not_served()
    {
        var response = await factory.CreateClient().GetAsync("/api/catalog/departments", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

