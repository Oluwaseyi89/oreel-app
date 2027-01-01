namespace Oreel.Common.Storage;

/// <summary>Keeps uploaded files (such as product imagery) in a bucket that serves them publicly.</summary>
public interface IObjectStorage
{
    /// <summary>Stores <paramref name="content"/> under <paramref name="key"/> and returns the URL it is served from.</summary>
    /// <exception cref="ArgumentException">The key is empty or could reach outside the bucket.</exception>
    /// <exception cref="ObjectStorageUnavailableException">No storage provider is configured.</exception>
    /// <exception cref="ObjectStorageException">The provider refused the upload.</exception>
    Task<Uri> UploadAsync(string key, Stream content, string contentType, CancellationToken cancellationToken);
}
