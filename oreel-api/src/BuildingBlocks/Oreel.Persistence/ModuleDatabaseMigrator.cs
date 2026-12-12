using Microsoft.Extensions.DependencyInjection;

namespace Oreel.Persistence;

public static class ModuleDatabaseMigrator
{
    /// <summary>Applies every registered module's pending migrations. Schema changes happen only here.</summary>
    public static async Task MigrateModuleDatabasesAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        foreach (var database in services.GetServices<IModuleDatabase>())
        {
            await database.MigrateAsync(cancellationToken);
        }
    }
}
