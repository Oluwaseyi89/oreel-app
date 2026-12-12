using Microsoft.EntityFrameworkCore;
using Oreel.Persistence;

namespace Oreel.Reviews.Infrastructure;

internal sealed class ReviewsDesignTimeDbContextFactory() : ModuleDesignTimeDbContextFactory<ReviewsDbContext>(ReviewsDbContext.Schema)
{
    protected override ReviewsDbContext Create(DbContextOptions<ReviewsDbContext> options) => new(options);
}
