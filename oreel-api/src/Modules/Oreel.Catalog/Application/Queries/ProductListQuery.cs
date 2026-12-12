namespace Oreel.Catalog.Application;

/// <summary>Raw listing parameters as they arrive from the query string.</summary>
public sealed record ProductListQuery(
    string? Q = null,
    string? Department = null,
    string? Category = null,
    string? Sort = null,
    int? Page = null,
    int? PageSize = null);
