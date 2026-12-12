using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Oreel.EventBus;
using Oreel.Identity.Contracts;
using Oreel.Notifications.Application;
using Oreel.Orders.Contracts;
using Oreel.Persistence;
using Oreel.SharedKernel;

namespace Oreel.Notifications.Infrastructure;

public static class NotificationsModule
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.AddModuleDbContext<NotificationsDbContext>(configuration, NotificationsDbContext.Schema);

        services.AddScoped<EfNotificationsRepository>();
        services.AddScoped<INotificationRepository>(sp => sp.GetRequiredService<EfNotificationsRepository>());
        services.AddScoped<INotificationsUnitOfWork>(sp => sp.GetRequiredService<EfNotificationsRepository>());
        services.TryAddSingleton<INotificationSender, LoggingNotificationSender>();

        services.AddScoped<NotificationHandlers>();
        services.AddScoped<IDomainEventHandler<UserRegistered>>(sp => sp.GetRequiredService<NotificationHandlers>());
        services.AddScoped<IDomainEventHandler<OrderPlaced>>(sp => sp.GetRequiredService<NotificationHandlers>());
        services.AddScoped<IDomainEventHandler<OrderStatusChanged>>(sp => sp.GetRequiredService<NotificationHandlers>());

        services.AddScoped<DispatchNotifications>();
        services.AddScoped<Inbox>();
        return services;
    }
}
