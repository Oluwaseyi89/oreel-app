using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oreel.Catalog.Infrastructure;
using Oreel.Testing;

[assembly: AssemblyFixture(typeof(Oreel.Catalog.Tests.Infrastructure.CatalogDatabaseFixture))]

namespace Oreel.Catalog.Tests.Infrastructure;

/// <summary>One migrated catalog database shared by this assembly's integration tests.</summary>
public sealed class CatalogDatabaseFixture : ModuleDatabaseFixture, IAsyncLifetime
{
    protected override string Purpose => "catalog";

    protected override void ConfigureServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddCatalogModule(configuration);
}
