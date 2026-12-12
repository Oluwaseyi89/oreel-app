using Microsoft.EntityFrameworkCore;
using Oreel.Persistence;

namespace Oreel.Identity.Infrastructure;

internal sealed class AccountsDesignTimeDbContextFactory() : ModuleDesignTimeDbContextFactory<AccountsDbContext>(AccountsDbContext.Schema)
{
    protected override AccountsDbContext Create(DbContextOptions<AccountsDbContext> options) => new(options);
}
