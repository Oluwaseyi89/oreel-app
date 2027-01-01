using Oreel.SharedKernel;

namespace Oreel.Catalog.Domain;

public static class CatalogErrors
{
    public static readonly Error NameRequired = Error.Validation("catalog.product.name_required", "A product needs a name.");
    public static readonly Error SlugInvalid = Error.Validation("catalog.product.slug_invalid", "Slugs use lowercase letters, digits and single hyphens.");
    public static readonly Error NoVariants = Error.Validation("catalog.product.no_variants", "Add at least one variant before publishing.");
    public static readonly Error ColorUnknown = Error.Validation("catalog.variant.color_unknown", "Add the colour to the product before using it on a variant.");
    public static readonly Error ColorDuplicate = Error.Conflict("catalog.product.color_duplicate", "The product already has that colour.");
    public static readonly Error SkuDuplicate = Error.Conflict("catalog.variant.sku_duplicate", "Another variant already uses that SKU.");
    public static readonly Error OptionDuplicate = Error.Conflict("catalog.variant.option_duplicate", "A variant with that colour and size already exists.");
    public static readonly Error PriceInvalid = Error.Validation("catalog.variant.price_invalid", "Price must be greater than zero.");
    public static readonly Error CompareAtInvalid = Error.Validation("catalog.variant.compare_at_invalid", "Compare-at price must be higher than the price.");
    public static readonly Error StockInvalid = Error.Validation("catalog.inventory.stock_invalid", "Stock cannot be negative.");
    public static readonly Error QuantityInvalid = Error.Validation("catalog.inventory.quantity_invalid", "Quantity must be greater than zero.");
    public static readonly Error InsufficientStock = Error.Conflict("catalog.inventory.insufficient", "Not enough stock for that variant.");
    public static readonly Error BelowReserved = Error.Conflict("catalog.inventory.below_reserved", "Stock cannot drop below the quantity already reserved.");
    public static readonly Error MediaEmpty = Error.Validation("catalog.media.empty", "The file is empty.");
    public static readonly Error MediaTooLarge = Error.Validation("catalog.media.too_large", "Images must be 5 MB or smaller.");
    public static readonly Error MediaUnsupportedType = Error.Validation("catalog.media.unsupported_type", "Upload a JPEG, PNG or WebP image.");
    public static readonly Error StorageNotConfigured = Error.Unavailable("storage.not_configured", "Image uploads are not configured on this server.");
    public static readonly Error InventoryBusy = Error.Conflict("catalog.inventory.busy", "Stock is being updated; please retry.");
    public static readonly Error RatingInvalid = Error.Validation("catalog.review.rating_invalid", "Ratings run from 1 to 5.");

    public static readonly Error SortInvalid = Error.Validation("catalog.query.sort_invalid", "Sort by recommended, newest, price-asc, price-desc or rating.");
    public static readonly Error SlugTaken = Error.Conflict("catalog.product.slug_taken", "Another product already uses that slug.");

    public static Error CategoryNotFound(string slug) => Error.NotFound("catalog.category.not_found", $"No category '{slug}'.");

    public static Error ProductNotFound(string slug) => Error.NotFound("catalog.product.not_found", $"No product '{slug}'.");

    public static Error VariantNotFound(Guid id) => Error.NotFound("catalog.variant.not_found", $"No variant '{id}'.");
}
