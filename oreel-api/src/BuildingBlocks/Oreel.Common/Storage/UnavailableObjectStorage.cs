namespace Oreel.Common.Storage;

/// <summary>Used when no provider is configured, so uploads fail clearly instead of at startup.</summary>
public sealed class UnavailableObjectStorage : IObjectStorage
{
    public Task<Uri> UploadAsync(string key, Stream content, string contentType, CancellationToken cancellationToken) =>
        throw new ObjectStorageUnavailableException();
}
