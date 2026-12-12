using Oreel.Orders.Domain;

namespace Oreel.Orders.Application;

public interface ICartRepository
{
    Task<Cart?> FindAsync(Guid cartId, CancellationToken cancellationToken);

    Task<Cart?> FindByOwnerAsync(Guid ownerId, CancellationToken cancellationToken);

    void Add(Cart cart);

    void Remove(Cart cart);
}

public interface IOrderRepository
{
    Task<Order?> FindByIdAsync(Guid orderId, CancellationToken cancellationToken);

    Task<Order?> FindByNumberAsync(string number, CancellationToken cancellationToken);

    /// <summary>Newest first; filters are optional.</summary>
    Task<(IReadOnlyList<Order> Items, int Total)> ListAsync(Guid? userId, OrderStatus? status, int skip, int take, CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> ListAwaitingPaymentSinceAsync(DateTimeOffset placedBefore, CancellationToken cancellationToken);

    void Add(Order order);
}

public interface IOrdersUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

/// <summary>Human-friendly, unguessable order references such as OR7K3M9QXT.</summary>
public interface IOrderNumberGenerator
{
    string Next();
}
