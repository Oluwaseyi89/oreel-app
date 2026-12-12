using Microsoft.EntityFrameworkCore;
using Oreel.Orders.Contracts;
using Oreel.Orders.Domain;

namespace Oreel.Orders.Infrastructure;

/// <summary>A shopper has "received" a product once an order containing it is delivered and not refunded.</summary>
internal sealed class EfPurchaseVerifier(OrdersDbContext db) : IPurchaseVerifier
{
    public Task<bool> HasReceivedAsync(Guid userId, Guid productId, CancellationToken cancellationToken) =>
        db.Orders.AsNoTracking().AnyAsync(
            o => o.UserId == userId && o.Status == OrderStatus.Delivered && o.Lines.Any(l => l.ProductId == productId),
            cancellationToken);
}
