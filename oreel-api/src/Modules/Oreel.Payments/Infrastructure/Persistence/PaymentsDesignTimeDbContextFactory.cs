using Microsoft.EntityFrameworkCore;
using Oreel.Persistence;

namespace Oreel.Payments.Infrastructure;

internal sealed class PaymentsDesignTimeDbContextFactory() : ModuleDesignTimeDbContextFactory<PaymentsDbContext>(PaymentsDbContext.Schema)
{
    protected override PaymentsDbContext Create(DbContextOptions<PaymentsDbContext> options) => new(options);
}
