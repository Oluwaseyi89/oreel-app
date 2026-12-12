using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Oreel.Testing;

[assembly: AssemblyFixture(typeof(Oreel.Api.Tests.OreelApiFactory))]

namespace Oreel.Api.Tests;

/// <summary>
/// The real API host over a throwaway database. The schema comes from the modules' migrations,
/// applied by the host's own startup migration step.
/// </summary>
public sealed class OreelApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@oreel.test";
    public const string SandboxSecret = "sandbox-webhook-secret";

    private PostgresTestDatabase? _database;

    public async ValueTask InitializeAsync()
    {
        _database = await PostgresTestDatabase.CreateAsync("api");
        _ = Server; // start the host now so migrations run once, up front
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Oreel", _database!.ConnectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Seed:DemoCatalog", "false");
        builder.UseSetting("Jwt:SigningKey", "api-tests-signing-key-at-least-32-bytes!!");
        builder.UseSetting("Identity:AdminEmails:0", AdminEmail);
        builder.UseSetting("RateLimiting:AuthPermitsPerMinute", "10000");
        builder.UseSetting("Payments:Sandbox:Enabled", "true");
        builder.UseSetting("Payments:Sandbox:WebhookSecret", SandboxSecret);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (_database is not null)
        {
            await _database.DisposeAsync();
        }
    }
}
