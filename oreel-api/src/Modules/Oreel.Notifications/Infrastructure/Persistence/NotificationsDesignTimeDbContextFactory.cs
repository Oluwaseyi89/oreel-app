using Microsoft.EntityFrameworkCore;
using Oreel.Persistence;

namespace Oreel.Notifications.Infrastructure;

internal sealed class NotificationsDesignTimeDbContextFactory() : ModuleDesignTimeDbContextFactory<NotificationsDbContext>(NotificationsDbContext.Schema)
{
    protected override NotificationsDbContext Create(DbContextOptions<NotificationsDbContext> options) => new(options);
}
