using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Oreel.Catalog.Infrastructure;
using Oreel.EventBus;
using Oreel.Notifications.Infrastructure;
using Oreel.Orders.Infrastructure;
using Oreel.Payments.Infrastructure;
using Oreel.SharedKernel;
using Oreel.Worker.Jobs;
using Oreel.Worker.Scheduling;

namespace Oreel.Worker;

/// <summary>
/// Composition root for background work. It hosts the modules whose events the jobs trigger
/// (an expired order releases stock in Catalog and notifies the shopper), but serves no HTTP.
/// </summary>
public static class WorkerComposition
{
    public static IServiceCollection AddOreelWorker(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.AddInProcessEventBus();

        services
            .AddCatalogModule(configuration)
            .AddOrdersModule(configuration)
            .AddPaymentsModule(configuration)
            .AddNotificationsModule(configuration);

        services
            .AddRecurringJob<ExpireStaleOrdersJob>(configuration, "ExpireStaleOrders", TimeSpan.FromMinutes(1))
            .AddRecurringJob<SyncFxRatesJob>(configuration, "SyncFxRates", TimeSpan.FromHours(6))
            .AddRecurringJob<DispatchNotificationsJob>(configuration, "DispatchNotifications", TimeSpan.FromSeconds(30));
        return services;
    }
}
