using Microsoft.Extensions.Configuration;

namespace Oreel.Testing;

/// <summary>
/// Where integration tests find a PostgreSQL server they may create databases on.
/// Set it once with:
///   dotnet user-secrets set --id oreel-api-tests "ConnectionStrings:TestServer" "Host=...;Username=...;Password=...;Database=postgres"
/// or the OREEL_TEST_SERVER environment variable (CI).
/// </summary>
public static class TestConfiguration
{
    public const string UserSecretsId = "oreel-api-tests";

    private static readonly Lazy<string> Server = new(() =>
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(UserSecretsId)
            .AddEnvironmentVariables()
            .Build();

        return configuration["OREEL_TEST_SERVER"]
            ?? configuration.GetConnectionString("TestServer")
            ?? throw new InvalidOperationException(
                "No test PostgreSQL server configured. Set user-secret 'ConnectionStrings:TestServer' (id oreel-api-tests) or OREEL_TEST_SERVER.");
    });

    public static string ServerConnectionString => Server.Value;
}
