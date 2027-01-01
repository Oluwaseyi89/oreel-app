using Oreel.Catalog.Domain;
using Oreel.Common.Storage;
using Oreel.SharedKernel;

namespace Oreel.Catalog.Application;

public sealed record UploadedImage(string Key, Uri Url);

/// <summary>
/// Stores a product image in the bucket. The format is read from the file's own bytes, never from
/// its name or declared type, so only real JPEG, PNG and WebP images are published.
/// </summary>
public sealed class UploadProductImage(IObjectStorage storage)
{
    public const long MaxBytes = 5 * 1024 * 1024;

    private sealed record ImageFormat(string Extension, string ContentType);

    private static readonly ImageFormat Jpeg = new(".jpg", "image/jpeg");
    private static readonly ImageFormat Png = new(".png", "image/png");
    private static readonly ImageFormat Webp = new(".webp", "image/webp");

    public async Task<Result<UploadedImage>> HandleAsync(Stream content, long length, CancellationToken cancellationToken)
    {
        if (length == 0)
        {
            return CatalogErrors.MediaEmpty;
        }

        if (length > MaxBytes)
        {
            return CatalogErrors.MediaTooLarge;
        }

        var header = new byte[12];
        var read = await content.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        if (Detect(header.AsSpan(0, read)) is not { } format)
        {
            return CatalogErrors.MediaUnsupportedType;
        }

        content.Position = 0;
        var key = $"products/{Guid.CreateVersion7():N}{format.Extension}";
        try
        {
            return new UploadedImage(key, await storage.UploadAsync(key, content, format.ContentType, cancellationToken));
        }
        catch (ObjectStorageUnavailableException)
        {
            return CatalogErrors.StorageNotConfigured;
        }
    }

    private static ImageFormat? Detect(ReadOnlySpan<byte> header) => header switch
    {
        [0xFF, 0xD8, 0xFF, ..] => Jpeg,
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, ..] => Png,
        [(byte)'R', (byte)'I', (byte)'F', (byte)'F', _, _, _, _, (byte)'W', (byte)'E', (byte)'B', (byte)'P', ..] => Webp,
        _ => null,
    };
}
