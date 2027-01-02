using Microsoft.EntityFrameworkCore;
using Npgsql;
using Oreel.Catalog.Contracts;
using Oreel.Catalog.Domain;
using Oreel.SharedKernel;

namespace Oreel.Catalog.Infrastructure;

/// <summary>
/// Reserves stock under row locks (SELECT … FOR UPDATE, in id order to avoid deadlocks),
/// so concurrent checkouts can never oversell a variant. Each operation starts from a clean
/// change tracker so locked rows are read fresh and a failed attempt leaves nothing behind.
/// </summary>
internal sealed class EfInventory(CatalogDbContext db) : IInventory
{
    public async Task<Result> ReserveAsync(Guid orderId, IReadOnlyList<StockRequest> lines, CancellationToken cancellationToken)
    {
        var requested = lines
            .GroupBy(l => l.VariantId)
            .Select(g => (VariantId: g.Key, Quantity: g.Sum(l => l.Quantity)))
            .ToList();

        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (await db.Reservations.AnyAsync(r => r.OrderId == orderId, cancellationToken))
        {
            return Result.Success();
        }

        var variants = await LockVariantsAsync(requested.Select(r => r.VariantId).ToArray(), cancellationToken);
        foreach (var (variantId, quantity) in requested)
        {
            if (!variants.TryGetValue(variantId, out var variant))
            {
                db.ChangeTracker.Clear();
                return CatalogErrors.VariantNotFound(variantId);
            }

            var reserved = variant.Reserve(quantity);
            if (reserved.IsFailure)
            {
                db.ChangeTracker.Clear();
                return reserved;
            }

            db.Reservations.Add(new StockReservation(orderId, variantId, quantity));
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A concurrent call already reserved this order.
            db.ChangeTracker.Clear();
            return Result.Success();
        }
    }

    public Task CommitAsync(Guid orderId, CancellationToken cancellationToken) =>
        SettleAsync(orderId, (reservation, variant) => reservation.Commit(variant), cancellationToken);

    public Task ReleaseAsync(Guid orderId, CancellationToken cancellationToken) =>
        SettleAsync(orderId, (reservation, variant) => reservation.Release(variant), cancellationToken);

    private async Task SettleAsync(Guid orderId, Action<StockReservation, ProductVariant> settle, CancellationToken cancellationToken)
    {
        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var held = await db.Reservations
            .FromSql($"SELECT * FROM oreel_catalog.stock_reservations WHERE order_id = {orderId} AND status = 'Held' FOR UPDATE")
            .ToListAsync(cancellationToken);
        if (held.Count == 0)
        {
            return;
        }

        var variants = await LockVariantsAsync(held.Select(r => r.VariantId).ToArray(), cancellationToken);
        foreach (var reservation in held)
        {
            settle(reservation, variants[reservation.VariantId]);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<Dictionary<Guid, ProductVariant>> LockVariantsAsync(Guid[] ids, CancellationToken cancellationToken) =>
        await db.Variants
            .FromSql($"SELECT *, xmin FROM oreel_catalog.product_variants WHERE id = ANY({ids}) ORDER BY id FOR UPDATE")
            .ToDictionaryAsync(v => v.Id, cancellationToken);
}
