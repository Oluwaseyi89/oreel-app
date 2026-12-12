using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Oreel.Worker.Scheduling;

/// <summary>
/// Runs <typeparamref name="TJob"/> on a fixed interval, each run in its own DI scope (and so its own
/// DbContexts). A failed run is logged and the schedule carries on.
/// </summary>
public sealed partial class RecurringJobService<TJob>(
    IServiceScopeFactory scopes,
    JobSchedule<TJob> schedule,
    ILogger<RecurringJobService<TJob>> logger) : BackgroundService
    where TJob : IScheduledJob
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(schedule.Interval);
        do
        {
            await RunOnceAsync(stoppingToken);
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var processed = await scope.ServiceProvider.GetRequiredService<TJob>().RunAsync(stoppingToken);
            if (processed > 0)
            {
                LogProcessed(typeof(TJob).Name, processed);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            LogFailed(ex, typeof(TJob).Name);
        }
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken stoppingToken)
    {
        try
        {
            return await timer.WaitForNextTickAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Job} processed {Count} item(s)")]
    private partial void LogProcessed(string job, int count);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Job} failed; it will run again on schedule")]
    private partial void LogFailed(Exception exception, string job);
}
