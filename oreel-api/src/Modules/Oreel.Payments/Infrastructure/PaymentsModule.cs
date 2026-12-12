using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Oreel.Payments.Application;
using Oreel.Payments.Contracts;
using Oreel.Persistence;
using Oreel.SharedKernel;

namespace Oreel.Payments.Infrastructure;

public static class PaymentsModule
{
    /// <summary>
    /// Registers enabled providers in priority order: Paystack takes cards when configured; the sandbox
    /// (development only) takes whatever is left, including crypto.
    /// </summary>
    public static IServiceCollection AddPaymentsModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.AddModuleDbContext<PaymentsDbContext>(configuration, PaymentsDbContext.Schema);

        services.AddOptions<SandboxOptions>().Bind(configuration.GetSection(SandboxOptions.Section));
        services.AddOptions<PaystackOptions>().Bind(configuration.GetSection(PaystackOptions.Section));

        if (configuration.GetValue<bool>($"{PaystackOptions.Section}:Enabled"))
        {
            services.AddHttpClient<PaystackPaymentProvider>((sp, client) =>
                client.BaseAddress = new Uri(sp.GetRequiredService<IOptions<PaystackOptions>>().Value.BaseUrl));
            services.AddScoped<IPaymentProvider>(sp => sp.GetRequiredService<PaystackPaymentProvider>());
        }

        if (configuration.GetValue<bool>($"{SandboxOptions.Section}:Enabled"))
        {
            services.AddSingleton<SandboxPaymentProvider>();
            services.AddSingleton<IPaymentProvider>(sp => sp.GetRequiredService<SandboxPaymentProvider>());
        }

        services.AddScoped<EfPaymentsRepository>();
        services.AddScoped<IPaymentRepository>(sp => sp.GetRequiredService<EfPaymentsRepository>());
        services.AddScoped<IPaymentsUnitOfWork>(sp => sp.GetRequiredService<EfPaymentsRepository>());

        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<HandlePaymentWebhook>();
        return services;
    }
}
