using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Oreel.Worker.Scheduling;

public static class SchedulingServiceCollectionExtensions
{
    /// <summary>
    /// Registers <typeparamref name="TJob"/> and its runner. The interval is read from
    /// Jobs:{name}:IntervalSeconds, falling back to <paramref name="defaultInterval"/>.
    /// </summary>
    public static IServiceCollection AddRecurringJob<TJob>(this IServiceCollection services, IConfiguration configuration, string name, TimeSpan defaultInterval)
        where TJob : class, IScheduledJob
    {
        var seconds = configuration.GetValue<double?>($"Jobs:{name}:IntervalSeconds");
        services.AddSingleton(new JobSchedule<TJob>(seconds is > 0 ? TimeSpan.FromSeconds(seconds.Value) : defaultInterval));
        services.AddScoped<TJob>();
        services.AddHostedService<RecurringJobService<TJob>>();
        return services;
    }
}
