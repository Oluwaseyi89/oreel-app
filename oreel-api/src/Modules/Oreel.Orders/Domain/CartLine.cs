namespace Oreel.Orders.Domain;

public sealed class CartLine
{
    private CartLine() { }

    internal CartLine(Guid variantId, int quantity)
    {
        VariantId = variantId;
        Quantity = quantity;
    }

    public Guid VariantId { get; private set; }
    public int Quantity { get; internal set; }
}
