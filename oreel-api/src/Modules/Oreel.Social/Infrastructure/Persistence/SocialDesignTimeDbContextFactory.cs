using Microsoft.EntityFrameworkCore;
using Oreel.Persistence;

namespace Oreel.Social.Infrastructure;

internal sealed class SocialDesignTimeDbContextFactory() : ModuleDesignTimeDbContextFactory<SocialDbContext>(SocialDbContext.Schema)
{
    protected override SocialDbContext Create(DbContextOptions<SocialDbContext> options) => new(options);
}
