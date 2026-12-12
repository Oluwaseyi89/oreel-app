using Microsoft.EntityFrameworkCore;
using Oreel.Persistence;

namespace Oreel.Catalog.Infrastructure;

internal sealed class CatalogDesignTimeDbContextFactory() : ModuleDesignTimeDbContextFactory<CatalogDbContext>(CatalogDbContext.Schema)
{
    protected override CatalogDbContext Create(DbContextOptions<CatalogDbContext> options) => new(options);
}
