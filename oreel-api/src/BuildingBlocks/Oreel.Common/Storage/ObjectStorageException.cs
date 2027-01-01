namespace Oreel.Common.Storage;

/// <summary>The storage provider refused or failed an operation.</summary>
public class ObjectStorageException(string message) : Exception(message);

/// <summary>This server has no storage provider configured.</summary>
public sealed class ObjectStorageUnavailableException()
    : ObjectStorageException("Object storage is not configured. Set Storage:Provider to enable uploads.");
