using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oreel.Persistence;

namespace Oreel.Api.Tests;

/// <summary>Every module's model must be fully described by its migrations.</summary>
public class MigrationTests(OreelApiFactory factory)
{
    [Fact]
    public async Task All_module_databases_are_migrated_with_no_model_drift()
    {
        var databases = factory.Services.GetServices<IModuleDatabase>().ToList();
        Assert.NotEmpty(databases);

        await using var scope = factory.Services.CreateAsyncScope();
        foreach (var context in scope.ServiceProvider.GetServices<DbContext>().Concat(ModuleContexts(scope.ServiceProvider)))
        {
            Assert.Empty(await context.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken));
            Assert.False(context.Database.HasPendingModelChanges(), $"{context.GetType().Name} has model changes without a migration.");
        }
    }

    private static IEnumerable<DbContext> ModuleContexts(IServiceProvider services) =>
        typeof(Program).Assembly.GetReferencedAssemblies()
            .Select(System.Reflection.Assembly.Load)
            .SelectMany(a => a.GetExportedTypes())
            .Where(t => t.IsSubclassOf(typeof(DbContext)) && !t.IsAbstract)
            .Select(t => (DbContext)services.GetRequiredService(t));
}
