using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Oreel.Persistence;

public static class PersistenceServiceCollectionExtensions
{
    public const string ConnectionStringName = "Oreel";

    /// <summary>
    /// Registers a module's DbContext against the shared PostgreSQL database, isolated in its own
    /// schema with its own migrations history, snake_case naming and post-commit event dispatch.
    /// </summary>
    public static IServiceCollection AddModuleDbContext<TContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        string schema)
        where TContext : DbContext
    {
        services.TryAddScoped<DomainEventDispatchInterceptor>();

        services.AddDbContext<TContext>((provider, options) =>
        {
            var connectionString = configuration.GetConnectionString(ConnectionStringName)
                ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");
            options.UseModuleNpgsql(connectionString, schema);
            options.AddInterceptors(provider.GetRequiredService<DomainEventDispatchInterceptor>());
        });

        services.AddSingleton<IModuleDatabase>(provider =>
            new ModuleDatabase<TContext>(provider.GetRequiredService<IServiceScopeFactory>(), schema));

        return services;
    }

    public static DbContextOptionsBuilder UseModuleNpgsql(
        this DbContextOptionsBuilder options,
        string connectionString,
        string schema) =>
        options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", schema))
            .UseSnakeCaseNamingConvention();
}
