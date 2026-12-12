using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oreel.Identity.Infrastructure;
using Oreel.Testing;

[assembly: AssemblyFixture(typeof(Oreel.Identity.Tests.Infrastructure.IdentityDatabaseFixture))]

namespace Oreel.Identity.Tests.Infrastructure;

public sealed class IdentityDatabaseFixture : ModuleDatabaseFixture, IAsyncLifetime
{
    public const string SigningKey = "test-signing-key-that-is-at-least-32-bytes-long!";

    protected override string Purpose => "identity";

    protected override IEnumerable<KeyValuePair<string, string?>> Settings =>
    [
        new("Jwt:Issuer", "oreel-api"),
        new("Jwt:Audience", "oreel-web"),
        new("Jwt:SigningKey", SigningKey),
        new("Identity:AdminEmails:0", "boss@oreel.test"),
    ];

    protected override void ConfigureServices(IServiceCollection services, IConfiguration configuration) =>
        services.AddIdentityModule(configuration);
}
