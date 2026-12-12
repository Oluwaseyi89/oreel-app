using Oreel.Common.Paging;
using Oreel.Orders.Domain;
using Oreel.SharedKernel;

namespace Oreel.Orders.Application;

public sealed class OrderQueries(IOrderRepository orders)
{
    public async Task<PagedResult<OrderDto>> ListForUserAsync(Guid userId, PageRequest page, CancellationToken cancellationToken) =>
        await ListAsync(userId, null, page, cancellationToken);

    public async Task<PagedResult<OrderDto>> ListAllAsync(OrderStatus? status, PageRequest page, CancellationToken cancellationToken) =>
        await ListAsync(null, status, page, cancellationToken);

    public async Task<Result<OrderDto>> GetForUserAsync(string number, Guid userId, CancellationToken cancellationToken)
    {
        var order = await orders.FindByNumberAsync(number, cancellationToken);
        return order is null || order.UserId != userId ? OrdersErrors.OrderNotFound(number) : order.ToDto();
    }

    public async Task<Result<OrderDto>> GetAsync(string number, CancellationToken cancellationToken)
    {
        var order = await orders.FindByNumberAsync(number, cancellationToken);
        return order is null ? OrdersErrors.OrderNotFound(number) : order.ToDto();
    }

    private async Task<PagedResult<OrderDto>> ListAsync(Guid? userId, OrderStatus? status, PageRequest page, CancellationToken cancellationToken)
    {
        var (items, total) = await orders.ListAsync(userId, status, page.Skip, page.PageSize, cancellationToken);
        return new PagedResult<OrderDto>(items.Select(o => o.ToDto()).ToList(), page.Page, page.PageSize, total);
    }
}
