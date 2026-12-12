using Oreel.SharedKernel;

namespace Oreel.Catalog.Domain;

public enum ReservationStatus
{
    Held,
    Committed,
    Released,
}

/// <summary>Units of one variant soft-held for an order until it is paid or abandoned.</summary>
public sealed class StockReservation : BaseEntity
{
    private StockReservation() { }

    public StockReservation(Guid orderId, Guid variantId, int quantity)
    {
        OrderId = orderId;
        VariantId = variantId;
        Quantity = quantity;
        Status = ReservationStatus.Held;
    }

    public Guid OrderId { get; private set; }
    public Guid VariantId { get; private set; }
    public int Quantity { get; private set; }
    public ReservationStatus Status { get; private set; }

    public void Commit(ProductVariant variant)
    {
        if (Status != ReservationStatus.Held)
        {
            return;
        }

        variant.CommitReservation(Quantity);
        Status = ReservationStatus.Committed;
        MarkUpdated();
    }

    public void Release(ProductVariant variant)
    {
        if (Status != ReservationStatus.Held)
        {
            return;
        }

        variant.ReleaseReservation(Quantity);
        Status = ReservationStatus.Released;
        MarkUpdated();
    }
}
