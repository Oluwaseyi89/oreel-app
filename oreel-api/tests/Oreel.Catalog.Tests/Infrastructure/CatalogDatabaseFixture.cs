using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oreel.Catalog.Infrastructure;
using Oreel.EventBus;
using Oreel.Persistence;
using Oreel.SharedKernel;
using Oreel.Testing;

[assembly: AssemblyFixture(typeof(Oreel.Catalog.Tests.Infrastructure.CatalogDatabaseFixture))]

namespace Oreel.Catalog.Tests.Infrastructure;

/// <summary>One migrated catalog database shared by this assembly's integration tests.</summary>
public sealed class CatalogDatabaseFixture : IAsyncLifetime
{
    private PostgresTestDatabase? _database;

    public ServiceProvider Services { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        _database = await PostgresTestDatabase.CreateAsync("catalog");
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"ConnectionStrings:{PersistenceServiceCollectionExtensions.ConnectionStringName}"] = _database.ConnectionString,
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IClock, SystemClock>();
        services.AddInProcessEventBus();
        services.AddCatalogModule(configuration);
        Services = services.BuildServiceProvider();

        await Services.MigrateModuleDatabasesAsync();
    }

    public AsyncServiceScope CreateScope() => Services.CreateAsyncScope();

    public async ValueTask DisposeAsync()
    {
        await Services.DisposeAsync();
        if (_database is not null)
        {
            await _database.DisposeAsync();
        }
    }
}
