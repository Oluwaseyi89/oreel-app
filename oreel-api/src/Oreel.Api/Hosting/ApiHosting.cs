using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Oreel.Common.Security;
using Oreel.EventBus;
using Oreel.Persistence;
using Oreel.SharedKernel;

namespace Oreel.Api.Hosting;

/// <summary>Cross-cutting HTTP concerns shared by every module's endpoints.</summary>
public static class ApiHosting
{
    private const string WebAppCorsPolicy = "web-app";

    public static IServiceCollection AddOreelApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddInProcessEventBus();

        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.AddProblemDetails();
        services.AddExceptionHandler<UniqueViolationExceptionHandler>();
        services.AddExceptionHandler<ConcurrencyConflictExceptionHandler>();
        services.AddOpenApi();
        services.AddHealthChecks();

        var origins = configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
        services.AddCors(options => options.AddPolicy(WebAppCorsPolicy, policy => policy
            .WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

        var permits = configuration.GetValue("RateLimiting:AuthPermitsPerMinute", 10);
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(OreelRateLimits.Auth, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = permits, Window = TimeSpan.FromMinutes(1) }));
        });

        return services;
    }

    public static WebApplication UseOreelApi(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseCors(WebAppCorsPolicy);
        app.UseMiddleware<CsrfHeaderMiddleware>();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.MapHealthChecks("/health");
        return app;
    }
}
