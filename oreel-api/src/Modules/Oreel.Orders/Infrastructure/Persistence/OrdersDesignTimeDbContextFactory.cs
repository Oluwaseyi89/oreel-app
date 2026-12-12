using Microsoft.EntityFrameworkCore;
using Oreel.Persistence;

namespace Oreel.Orders.Infrastructure;

internal sealed class OrdersDesignTimeDbContextFactory() : ModuleDesignTimeDbContextFactory<OrdersDbContext>(OrdersDbContext.Schema)
{
    protected override OrdersDbContext Create(DbContextOptions<OrdersDbContext> options) => new(options);
}
