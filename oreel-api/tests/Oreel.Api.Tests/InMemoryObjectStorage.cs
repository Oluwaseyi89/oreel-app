using System.Collections.Concurrent;
using Oreel.Common.Storage;

namespace Oreel.Api.Tests;

/// <summary>Stands in for the Supabase bucket: keeps uploads in memory so tests can inspect them.</summary>
public sealed class InMemoryObjectStorage : IObjectStorage
{
    public static readonly Uri PublicBase = new("https://storage.test/media/");

    public ConcurrentDictionary<string, (byte[] Content, string ContentType)> Objects { get; } = new();

    public async Task<Uri> UploadAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        Objects[key] = (buffer.ToArray(), contentType);
        return new Uri(PublicBase, key);
    }
}
