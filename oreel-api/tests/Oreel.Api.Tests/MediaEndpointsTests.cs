using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Oreel.Common.Storage;

namespace Oreel.Api.Tests;

public class MediaEndpointsTests(OreelApiFactory factory)
{
    private const int MaxBytes = 5 * 1024 * 1024;

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];
    private static readonly byte[] Webp = [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8, 1, 2, 3];

    private static MultipartFormDataContent Form(byte[] bytes, string fileName = "photo.png", string contentType = "image/png")
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { file, "file", fileName } };
    }

    public static TheoryData<byte[], string, string> Images => new()
    {
        { Png, ".png", "image/png" },
        { Jpeg, ".jpg", "image/jpeg" },
        { Webp, ".webp", "image/webp" },
    };

    [Theory]
    [MemberData(nameof(Images))]
    public async Task Admin_uploads_a_product_image_to_the_bucket(byte[] image, string extension, string contentType)
    {
        var admin = await factory.AdminAsync();

        // The name and declared type are deliberately wrong: the file's own bytes decide.
        var response = await admin.PostAsync("/api/v1/admin/catalog/media", Form(image, "upload.bin", "application/octet-stream"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.ReadJsonAsync();
        var key = body.GetProperty("key").GetString()!;
        Assert.StartsWith("products/", key);
        Assert.EndsWith(extension, key);
        Assert.Equal(new Uri(InMemoryObjectStorage.PublicBase, key).AbsoluteUri, body.GetProperty("url").GetString());
        Assert.Equal(new Uri(InMemoryObjectStorage.PublicBase, key), response.Headers.Location);
        var stored = factory.Storage.Objects[key];
        Assert.Equal(image, stored.Content);
        Assert.Equal(contentType, stored.ContentType);
    }

    [Theory]
    [InlineData(new byte[] { 0x3C, 0x73, 0x76, 0x67, 0x3E }, "catalog.media.unsupported_type")] // <svg>
    [InlineData(new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D }, "catalog.media.unsupported_type")] // %PDF-
    [InlineData(new byte[0], "catalog.media.empty")]
    public async Task Files_that_are_not_supported_images_are_refused(byte[] bytes, string code)
    {
        var admin = await factory.AdminAsync();
        var stored = factory.Storage.Objects.Count;

        var response = await admin.PostAsync("/api/v1/admin/catalog/media", Form(bytes), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(code, (await response.ReadJsonAsync()).ProblemCode());
        Assert.Equal(stored, factory.Storage.Objects.Count);
    }

    [Fact]
    public async Task Images_over_5_mb_are_refused()
    {
        var admin = await factory.AdminAsync();
        var tooBig = new byte[MaxBytes + 1];
        Png.CopyTo(tooBig, 0);

        var response = await admin.PostAsync("/api/v1/admin/catalog/media", Form(tooBig), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("catalog.media.too_large", (await response.ReadJsonAsync()).ProblemCode());
    }

    [Fact]
    public async Task Only_admins_can_upload()
    {
        var shopper = await factory.SignedInAsync();
        var anonymous = factory.BrowserClient();

        var asShopper = await shopper.PostAsync("/api/v1/admin/catalog/media", Form(Png), TestContext.Current.CancellationToken);
        var asAnonymous = await anonymous.PostAsync("/api/v1/admin/catalog/media", Form(Png), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Forbidden, asShopper.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, asAnonymous.StatusCode);
    }

    [Fact]
    public async Task Without_a_configured_bucket_uploads_report_service_unavailable()
    {
        await using var unconfigured = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.AddSingleton<IObjectStorage, UnavailableObjectStorage>()));
        var admin = await unconfigured.AdminAsync();

        var response = await admin.PostAsync("/api/v1/admin/catalog/media", Form(Png), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("storage.not_configured", (await response.ReadJsonAsync()).ProblemCode());
    }
}
