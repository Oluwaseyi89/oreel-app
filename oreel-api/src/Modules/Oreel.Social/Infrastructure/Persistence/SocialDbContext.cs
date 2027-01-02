using Microsoft.EntityFrameworkCore;
using Oreel.Social.Domain;

namespace Oreel.Social.Infrastructure;

public sealed class SocialDbContext(DbContextOptions<SocialDbContext> options) : DbContext(options)
{
    public const string Schema = "oreel_social";

    public DbSet<Pick> Picks => Set<Pick>();
    public DbSet<PickSave> PickSaves => Set<PickSave>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SocialDbContext).Assembly, type => type.Namespace == typeof(SocialDbContext).Namespace + ".Configurations");
    }
}
