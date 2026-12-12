using Oreel.SharedKernel;

namespace Oreel.Orders.Domain;

/// <summary>
/// A shopping bag. Guests get an anonymous cart addressed by its id; signing in claims it.
/// Prices are not stored: they are read from the catalog whenever the cart is viewed.
/// </summary>
public sealed class Cart : AggregateRoot
{
    public const int MaxQuantityPerLine = 10;
    public const int MaxLines = 50;

    private readonly List<CartLine> _lines = [];

    private Cart() { }

    public Guid? OwnerId { get; private set; }
    public IReadOnlyList<CartLine> Lines => _lines;
    public int ItemCount => _lines.Sum(l => l.Quantity);

    public static Cart Create(Guid? ownerId) => new() { OwnerId = ownerId };

    public bool IsAccessibleBy(Guid? userId) => OwnerId is null || OwnerId == userId;

    public Result SetQuantity(Guid variantId, int quantity)
    {
        if (quantity is < 0 or > MaxQuantityPerLine)
        {
            return OrdersErrors.QuantityInvalid;
        }

        var line = _lines.FirstOrDefault(l => l.VariantId == variantId);
        if (quantity == 0)
        {
            if (line is not null)
            {
                _lines.Remove(line);
            }
        }
        else if (line is not null)
        {
            line.Quantity = quantity;
        }
        else if (_lines.Count >= MaxLines)
        {
            return OrdersErrors.CartFull;
        }
        else
        {
            _lines.Add(new CartLine(variantId, quantity));
        }

        MarkUpdated();
        return Result.Success();
    }

    public void AssignTo(Guid ownerId)
    {
        OwnerId = ownerId;
        MarkUpdated();
    }

    /// <summary>Moves a guest cart's lines into this one, capping each line at the per-line maximum.</summary>
    public void MergeFrom(Cart other)
    {
        foreach (var line in other._lines)
        {
            var existing = _lines.FirstOrDefault(l => l.VariantId == line.VariantId)?.Quantity ?? 0;
            SetQuantity(line.VariantId, Math.Min(MaxQuantityPerLine, existing + line.Quantity));
        }

        other.Clear();
    }

    public void Clear()
    {
        _lines.Clear();
        MarkUpdated();
    }
}
