namespace Oreel.Api.Seeding;

public static class SeedingExtensions
{
    public static IServiceCollection AddDemoSeeding(this IServiceCollection services) =>
        services.AddScoped<DemoCatalogSeeder>();

    /// <summary>Seeds demo data when Seed:DemoCatalog is on (development only by default).</summary>
    public static async Task SeedDemoDataAsync(this IServiceProvider services, IConfiguration configuration, CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("Seed:DemoCatalog"))
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoCatalogSeeder>().SeedAsync(cancellationToken);
    }
}
