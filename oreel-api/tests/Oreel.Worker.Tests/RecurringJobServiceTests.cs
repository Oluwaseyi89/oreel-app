using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Oreel.Worker.Scheduling;

namespace Oreel.Worker.Tests;

public class RecurringJobServiceTests
{
    private sealed class CountingJob(Counter counter) : IScheduledJob
    {
        public Task<int> RunAsync(CancellationToken cancellationToken)
        {
            var run = Interlocked.Increment(ref counter.Runs);
            return run == 1 ? throw new InvalidOperationException("first run fails") : Task.FromResult(1);
        }
    }

    private sealed class Counter
    {
        public int Runs;
    }

    [Fact]
    public async Task Jobs_run_repeatedly_in_their_own_scope_and_survive_failures()
    {
        var counter = new Counter();
        var services = new ServiceCollection()
            .AddSingleton(counter)
            .AddScoped<CountingJob>()
            .BuildServiceProvider();
        var runner = new RecurringJobService<CountingJob>(
            services.GetRequiredService<IServiceScopeFactory>(),
            new JobSchedule<CountingJob>(TimeSpan.FromMilliseconds(20)),
            NullLogger<RecurringJobService<CountingJob>>.Instance);

        await ((IHostedService)runner).StartAsync(TestContext.Current.CancellationToken);
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (Volatile.Read(ref counter.Runs) < 3 && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        await ((IHostedService)runner).StopAsync(TestContext.Current.CancellationToken);

        Assert.True(counter.Runs >= 3, $"ran {counter.Runs} times");
    }
}
