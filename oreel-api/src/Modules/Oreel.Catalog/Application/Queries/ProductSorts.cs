namespace Oreel.Catalog.Application;

/// <summary>Public sort keys, shared with the web app's SORT_STRATEGIES.</summary>
public static class ProductSorts
{
    private static readonly Dictionary<string, ProductSort> Keys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["recommended"] = ProductSort.Recommended,
        ["newest"] = ProductSort.Newest,
        ["price-asc"] = ProductSort.PriceAsc,
        ["price-desc"] = ProductSort.PriceDesc,
        ["rating"] = ProductSort.Rating,
    };

    public static bool TryParse(string? key, out ProductSort sort)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            sort = ProductSort.Recommended;
            return true;
        }

        return Keys.TryGetValue(key.Trim(), out sort);
    }
}
