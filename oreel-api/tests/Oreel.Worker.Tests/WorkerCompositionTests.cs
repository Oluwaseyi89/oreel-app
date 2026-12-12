using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Oreel.Worker.Jobs;
using Oreel.Worker.Scheduling;

namespace Oreel.Worker.Tests;

public class WorkerCompositionTests
{
    private static ServiceProvider Build(Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Oreel"] = "Host=localhost;Database=unused;Username=unused",
                ["Payments:Sandbox:Enabled"] = "true",
            })
            .AddInMemoryCollection(settings ?? [])
            .Build();
        var services = new ServiceCollection().AddLogging();
        services.AddOreelWorker(configuration);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    [Fact]
    public void Every_job_and_its_dependencies_resolve()
    {
        using var provider = Build();
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ExpireStaleOrdersJob>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<SyncFxRatesJob>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<DispatchNotificationsJob>());
        Assert.Equal(3, provider.GetServices<IHostedService>().Count());
    }

    [Fact]
    public void Intervals_come_from_configuration()
    {
        using var provider = Build(new() { ["Jobs:DispatchNotifications:IntervalSeconds"] = "5" });

        Assert.Equal(TimeSpan.FromSeconds(5), provider.GetRequiredService<JobSchedule<DispatchNotificationsJob>>().Interval);
        Assert.Equal(TimeSpan.FromMinutes(1), provider.GetRequiredService<JobSchedule<ExpireStaleOrdersJob>>().Interval);
    }
}
