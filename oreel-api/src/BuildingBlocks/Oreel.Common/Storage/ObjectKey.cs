namespace Oreel.Common.Storage;

/// <summary>Validates object keys and escapes them for use in a URL path.</summary>
internal static class ObjectKey
{
    public static string Escape(string key)
    {
        var segments = key.Split('/');
        if (string.IsNullOrWhiteSpace(key) || segments.Any(segment => segment is "" or "." or ".."))
        {
            throw new ArgumentException($"'{key}' is not a valid object key.", nameof(key));
        }

        return string.Join('/', segments.Select(Uri.EscapeDataString));
    }
}
