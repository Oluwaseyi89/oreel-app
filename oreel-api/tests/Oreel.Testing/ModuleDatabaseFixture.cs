using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oreel.EventBus;
using Oreel.Persistence;

namespace Oreel.Testing;

/// <summary>
/// Base for a fixture that owns one throwaway database, registers one or more modules against it
/// and applies their migrations. Derived fixtures implement xunit's IAsyncLifetime through these
/// public InitializeAsync/DisposeAsync members.
/// </summary>
public abstract class ModuleDatabaseFixture
{
    private PostgresTestDatabase? _database;

    public ServiceProvider Services { get; private set; } = null!;

    protected abstract string Purpose { get; }

    protected abstract void ConfigureServices(IServiceCollection services, IConfiguration configuration);

    protected virtual IEnumerable<KeyValuePair<string, string?>> Settings => [];

    public async ValueTask InitializeAsync()
    {
        _database = await PostgresTestDatabase.CreateAsync(Purpose);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(Settings.Append(new(
                $"ConnectionStrings:{PersistenceServiceCollectionExtensions.ConnectionStringName}", _database.ConnectionString)))
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddInProcessEventBus();
        ConfigureServices(services, configuration);
        Services = services.BuildServiceProvider();

        await Services.MigrateModuleDatabasesAsync();
    }

    public AsyncServiceScope CreateScope() => Services.CreateAsyncScope();

    public async ValueTask DisposeAsync()
    {
        if (Services is not null)
        {
            await Services.DisposeAsync();
        }

        if (_database is not null)
        {
            await _database.DisposeAsync();
        }

        GC.SuppressFinalize(this);
    }
}
