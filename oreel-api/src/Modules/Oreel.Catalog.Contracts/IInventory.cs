using Oreel.SharedKernel;

namespace Oreel.Catalog.Contracts;

public sealed record StockRequest(Guid VariantId, int Quantity);

/// <summary>
/// Soft-holds stock for an order while it is paid for. All calls are idempotent per order,
/// so retried checkouts and redelivered events are safe.
/// </summary>
public interface IInventory
{
    Task<Result> ReserveAsync(Guid orderId, IReadOnlyList<StockRequest> lines, CancellationToken cancellationToken);

    /// <summary>The order was paid: reserved units leave stock.</summary>
    Task CommitAsync(Guid orderId, CancellationToken cancellationToken);

    /// <summary>The order was cancelled or expired: reserved units become available again.</summary>
    Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken);
}
