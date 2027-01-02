namespace Oreel.Common.Http;

/// <summary>
/// The API's versioned URL space. Every module endpoint lives under <see cref="Prefix"/>; a new major
/// version gets its own prefix so existing clients keep working while they move over.
/// </summary>
public static class OreelApiRoutes
{
    public const int CurrentMajorVersion = 1;

    /// <summary>Route template that captures the version segment, e.g. /api/v1.</summary>
    public const string Template = "/api/v{version:apiVersion}";

    /// <summary>The current version's prefix, for building links such as Location headers.</summary>
    public const string Prefix = "/api/v1";
}
