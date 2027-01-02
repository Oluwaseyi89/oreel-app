using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Asp.Versioning;
using Microsoft.AspNetCore.HttpOverrides;
using Oreel.Common.Http;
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

        // Versions are part of the URL (/api/v1/...), which keeps them visible to proxies, caches and
        // cookie paths. Responses report the supported versions in api-supported-versions.
        services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(OreelApiRoutes.CurrentMajorVersion, 0);
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
            options.ReportApiVersions = true;
        });

        if (BehindProxies(configuration))
        {
            // Render's proxy (and, for browser traffic, the storefront's server in front of it) sit before
            // the API. Their addresses are not fixed, so the hop count alone decides which X-Forwarded-For
            // entry is the client: ForwardLimit counts entries from the right, one per proxy.
            services.Configure<ForwardedHeadersOptions>(options =>
            {
                options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                options.ForwardLimit = configuration.GetValue("ForwardedHeaders:ForwardLimit", 1);
                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
            });
        }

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
        if (BehindProxies(app.Configuration))
        {
            // First, so rate limiting and everything after it see the real client address and scheme.
            app.UseForwardedHeaders();
        }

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

    private static bool BehindProxies(IConfiguration configuration) => configuration.GetValue<bool>("ForwardedHeaders:Enabled");
}
