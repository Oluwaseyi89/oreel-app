using Oreel.SharedKernel;

namespace Oreel.Catalog.Domain;

/// <summary>One purchasable combination of colour and size, with its own SKU, price and stock.</summary>
public sealed class ProductVariant : BaseEntity
{
    private ProductVariant() { }

    internal ProductVariant(Guid productId, NewVariant spec, int position)
    {
        ProductId = productId;
        Sku = spec.Sku.Trim();
        ColorName = spec.Color;
        Size = spec.Size;
        PriceCents = spec.PriceCents;
        CompareAtCents = spec.CompareAtCents;
        StockOnHand = spec.Stock;
        Position = position;
    }

    public Guid ProductId { get; private set; }
    public string Sku { get; private set; } = null!;
    public string ColorName { get; private set; } = null!;
    public string Size { get; private set; } = null!;
    public long PriceCents { get; private set; }
    public long? CompareAtCents { get; private set; }
    public int StockOnHand { get; private set; }
    public int Reserved { get; private set; }
    public int Position { get; private set; }

    public int Available => StockOnHand - Reserved;
    public bool IsOnSale => CompareAtCents > PriceCents;

    public Result Reserve(int quantity)
    {
        if (quantity <= 0)
        {
            return CatalogErrors.QuantityInvalid;
        }

        if (quantity > Available)
        {
            return CatalogErrors.InsufficientStock;
        }

        Reserved += quantity;
        return Result.Success();
    }

    /// <summary>The reserved units were sold: they leave stock for good.</summary>
    public void CommitReservation(int quantity)
    {
        var units = Math.Min(quantity, Reserved);
        Reserved -= units;
        StockOnHand -= units;
    }

    public void ReleaseReservation(int quantity) => Reserved -= Math.Min(quantity, Reserved);

    public Result AdjustStock(int delta)
    {
        var next = StockOnHand + delta;
        if (next < 0)
        {
            return CatalogErrors.StockInvalid;
        }

        if (next < Reserved)
        {
            return CatalogErrors.BelowReserved;
        }

        StockOnHand = next;
        MarkUpdated();
        return Result.Success();
    }
}
