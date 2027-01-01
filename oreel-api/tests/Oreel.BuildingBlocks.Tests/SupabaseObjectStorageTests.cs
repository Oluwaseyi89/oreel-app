using System.Net;
using Microsoft.Extensions.Options;
using Oreel.Common.Storage;

namespace Oreel.BuildingBlocks.Tests;

public class SupabaseObjectStorageTests
{
    private const string SecretKey = "sb_secret_test";

    private sealed class StubHandler(HttpStatusCode status = HttpStatusCode.OK, string body = "{}") : HttpMessageHandler
    {
        public List<(HttpRequestMessage Request, byte[] Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = request.Content is null ? [] : await request.Content.ReadAsByteArrayAsync(cancellationToken);
            Requests.Add((request, content));
            return new HttpResponseMessage(status) { Content = new StringContent(body) };
        }
    }

    private static SupabaseObjectStorage Storage(StubHandler handler, string url = "https://abc.supabase.co", string key = SecretKey) =>
        new(new HttpClient(handler), Options.Create(new SupabaseStorageOptions { Url = url, SecretKey = key, Bucket = "media" }));

    [Fact]
    public async Task Upload_posts_the_object_to_the_bucket_and_returns_its_public_url()
    {
        var handler = new StubHandler();

        var url = await Storage(handler).UploadAsync("products/photo 1.png", new MemoryStream([1, 2, 3]), "image/png", TestContext.Current.CancellationToken);

        Assert.Equal(new Uri("https://abc.supabase.co/storage/v1/object/public/media/products/photo%201.png"), url);
        var (request, body) = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://abc.supabase.co/storage/v1/object/media/products/photo%201.png", request.RequestUri!.AbsoluteUri);
        Assert.Equal(SecretKey, request.Headers.GetValues("apikey").Single());
        Assert.Null(request.Headers.Authorization); // new-style keys go in apikey only; the gateway issues the JWT
        Assert.Equal("false", request.Headers.GetValues("x-upsert").Single());
        Assert.Equal("image/png", request.Content!.Headers.ContentType!.MediaType);
        Assert.Equal([1, 2, 3], body);
    }

    [Fact]
    public async Task Legacy_service_role_jwt_is_also_sent_as_a_bearer_token()
    {
        var handler = new StubHandler();
        const string legacyKey = "eyJhbGciOiJIUzI1NiJ9.eyJyb2xlIjoic2VydmljZV9yb2xlIn0.c2ln";

        await Storage(handler, key: legacyKey).UploadAsync("a.png", new MemoryStream([1]), "image/png", TestContext.Current.CancellationToken);

        var request = Assert.Single(handler.Requests).Request;
        Assert.Equal("Bearer", request.Headers.Authorization!.Scheme);
        Assert.Equal(legacyKey, request.Headers.Authorization.Parameter);
    }

    [Fact]
    public async Task A_trailing_slash_on_the_project_url_is_ignored()
    {
        var handler = new StubHandler();

        var url = await Storage(handler, url: "https://abc.supabase.co/").UploadAsync("a.png", new MemoryStream([1]), "image/png", TestContext.Current.CancellationToken);

        Assert.Equal("https://abc.supabase.co/storage/v1/object/media/a.png", Assert.Single(handler.Requests).Request.RequestUri!.AbsoluteUri);
        Assert.Equal(new Uri("https://abc.supabase.co/storage/v1/object/public/media/a.png"), url);
    }

    [Fact]
    public async Task A_refused_upload_throws_with_the_status_and_reason()
    {
        var handler = new StubHandler(HttpStatusCode.BadRequest, """{"message":"mime type not supported"}""");

        var error = await Assert.ThrowsAsync<ObjectStorageException>(() =>
            Storage(handler).UploadAsync("a.png", new MemoryStream([1]), "image/png", TestContext.Current.CancellationToken));

        Assert.Contains("400", error.Message);
        Assert.Contains("mime type not supported", error.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/a.png")]
    [InlineData("../a.png")]
    [InlineData("products/../../a.png")]
    public async Task Keys_that_could_escape_the_bucket_are_rejected(string key)
    {
        var handler = new StubHandler();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            Storage(handler).UploadAsync(key, new MemoryStream([1]), "image/png", TestContext.Current.CancellationToken));

        Assert.Empty(handler.Requests);
    }
}
