using Microsoft.EntityFrameworkCore;
using Oreel.Orders.Domain;

namespace Oreel.Orders.Infrastructure;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public const string Schema = "oreel_orders";

    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<Order> Orders => Set<Order>();
    internal DbSet<FxRateRecord> FxRates => Set<FxRateRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrdersDbContext).Assembly, type => type.Namespace == typeof(OrdersDbContext).Namespace + ".Configurations");
    }
}
