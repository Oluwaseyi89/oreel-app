using Microsoft.EntityFrameworkCore;
using Oreel.Orders.Application;
using Oreel.Orders.Domain;

namespace Oreel.Orders.Infrastructure;

internal sealed class EfOrdersRepository(OrdersDbContext db) : ICartRepository, IOrderRepository, IFxRateRepository, IOrdersUnitOfWork
{
    public Task<Cart?> FindAsync(Guid cartId, CancellationToken cancellationToken) =>
        db.Carts.FirstOrDefaultAsync(c => c.Id == cartId, cancellationToken);

    public Task<Cart?> FindByOwnerAsync(Guid ownerId, CancellationToken cancellationToken) =>
        db.Carts.FirstOrDefaultAsync(c => c.OwnerId == ownerId, cancellationToken);

    public void Add(Cart cart) => db.Carts.Add(cart);

    public void Remove(Cart cart) => db.Carts.Remove(cart);

    public Task<Order?> FindByIdAsync(Guid orderId, CancellationToken cancellationToken) =>
        db.Orders.FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

    public Task<Order?> FindByNumberAsync(string number, CancellationToken cancellationToken) =>
        db.Orders.FirstOrDefaultAsync(o => o.Number == number, cancellationToken);

    public async Task<(IReadOnlyList<Order> Items, int Total)> ListAsync(Guid? userId, OrderStatus? status, int skip, int take, CancellationToken cancellationToken)
    {
        var query = db.Orders.AsNoTracking();
        if (userId is { } user)
        {
            query = query.Where(o => o.UserId == user);
        }

        if (status is { } s)
        {
            query = query.Where(o => o.Status == s);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(o => o.PlacedAt).ThenBy(o => o.Id).Skip(skip).Take(take).ToListAsync(cancellationToken);
        return (items, total);
    }

    public async Task<IReadOnlyList<Order>> ListAwaitingPaymentSinceAsync(DateTimeOffset placedBefore, CancellationToken cancellationToken) =>
        await db.Orders
            .Where(o => o.PlacedAt < placedBefore && (o.Status == OrderStatus.Pending || o.Status == OrderStatus.PaymentProcessing))
            .OrderBy(o => o.PlacedAt)
            .Take(200)
            .ToListAsync(cancellationToken);

    public void Add(Order order) => db.Orders.Add(order);

    public async Task<decimal?> GetRateAsync(string currency, CancellationToken cancellationToken) =>
        await db.FxRates.Where(r => r.Currency == currency).Select(r => (decimal?)r.RatePerUsd).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<FxRateDto>> ListAsync(CancellationToken cancellationToken) =>
        await db.FxRates.AsNoTracking().OrderBy(r => r.Currency)
            .Select(r => new FxRateDto(r.Currency, r.RatePerUsd, r.UpdatedAt))
            .ToListAsync(cancellationToken);

    public async Task UpsertAsync(string currency, decimal rate, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var record = await db.FxRates.FirstOrDefaultAsync(r => r.Currency == currency, cancellationToken);
        if (record is null)
        {
            db.FxRates.Add(new FxRateRecord { Currency = currency, RatePerUsd = rate, UpdatedAt = at });
        }
        else
        {
            record.RatePerUsd = rate;
            record.UpdatedAt = at;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
