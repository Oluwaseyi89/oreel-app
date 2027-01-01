using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Oreel.Common.Storage;

namespace Oreel.BuildingBlocks.Tests;

public class ObjectStorageRegistrationTests
{
    private static ServiceProvider Build(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new ServiceCollection().AddObjectStorage(configuration).BuildServiceProvider();
    }

    [Fact]
    public async Task Without_a_provider_uploads_report_that_storage_is_unavailable()
    {
        using var provider = Build([]);

        var storage = provider.GetRequiredService<IObjectStorage>();

        await Assert.ThrowsAsync<ObjectStorageUnavailableException>(() =>
            storage.UploadAsync("a.png", new MemoryStream([1]), "image/png", TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Supabase_provider_uses_the_supabase_client()
    {
        using var provider = Build(new()
        {
            ["Storage:Provider"] = "Supabase",
            ["Storage:Supabase:Url"] = "https://abc.supabase.co",
            ["Storage:Supabase:SecretKey"] = "sb_secret_test",
            ["Storage:Supabase:Bucket"] = "media",
        });

        Assert.IsType<SupabaseObjectStorage>(provider.GetRequiredService<IObjectStorage>());
    }

    [Theory]
    [InlineData("Url", "")]
    [InlineData("Url", "not a url")]
    [InlineData("SecretKey", "")]
    [InlineData("Bucket", "")]
    public void Incomplete_supabase_settings_fail_validation(string setting, string value)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Storage:Provider"] = "Supabase",
            ["Storage:Supabase:Url"] = "https://abc.supabase.co",
            ["Storage:Supabase:SecretKey"] = "sb_secret_test",
            ["Storage:Supabase:Bucket"] = "media",
        };
        settings[$"Storage:Supabase:{setting}"] = value;
        using var provider = Build(settings);

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<SupabaseStorageOptions>>().Value);
    }

    [Fact]
    public void Unknown_providers_are_refused()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Storage:Provider"] = "Dropbox" }).Build();

        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddObjectStorage(configuration));
    }
}
