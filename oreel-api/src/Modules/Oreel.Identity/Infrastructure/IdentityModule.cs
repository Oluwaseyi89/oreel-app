using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Oreel.Common.Security;
using Oreel.Identity.Application;
using Oreel.Persistence;
using Oreel.SharedKernel;

namespace Oreel.Identity.Infrastructure;

public static class IdentityModule
{
    public static IServiceCollection AddIdentityModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton<IClock, SystemClock>();
        services.AddModuleDbContext<AccountsDbContext>(configuration, AccountsDbContext.Schema);

        services.AddOptions<AccountOptions>().Bind(configuration.GetSection(AccountOptions.Section));
        services.AddOptions<JwtOptions>().Bind(configuration.GetSection(JwtOptions.Section)).ValidateDataAnnotations().ValidateOnStart();

        services.AddScoped<EfAccountsRepository>();
        services.AddScoped<IUserRepository>(sp => sp.GetRequiredService<EfAccountsRepository>());
        services.AddScoped<IRefreshTokenRepository>(sp => sp.GetRequiredService<EfAccountsRepository>());
        services.AddScoped<IIdentityUnitOfWork>(sp => sp.GetRequiredService<EfAccountsRepository>());
        services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();

        services.AddScoped<HandleGenerator>();
        services.AddScoped<SessionIssuer>();
        services.AddScoped<RegisterUser>();
        services.AddScoped<LoginUser>();
        services.AddScoped<RefreshSession>();
        services.AddScoped<Logout>();
        services.AddScoped<GetProfile>();
        services.AddScoped<UpdateProfile>();
        return services;
    }

    /// <summary>Validates Oreel access tokens on incoming requests and defines the admin policy.</summary>
    public static IServiceCollection AddOreelAuthentication(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.MapInboundClaims = false;

                // Browsers send the access token as an HttpOnly cookie; other clients may still use the header.
                bearer.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (string.IsNullOrEmpty(context.Token)
                            && !context.Request.Headers.Authorization.Any()
                            && context.Request.Cookies.TryGetValue(OreelCookies.AccessToken, out var cookie))
                        {
                            context.Token = cookie;
                        }

                        return Task.CompletedTask;
                    },
                };
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Value.Issuer,
                    ValidAudience = jwt.Value.Audience,
                    IssuerSigningKey = JwtAccessTokenIssuer.SigningKey(jwt.Value),
                    NameClaimType = OreelClaims.Name,
                    RoleClaimType = OreelClaims.Role,
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(OreelPolicies.Admin, policy => policy.RequireRole(OreelRoles.Admin));
        return services;
    }
}
