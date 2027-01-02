using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Oreel.Common.Http;
using Oreel.Common.Security;
using Oreel.Identity.Application;

namespace Oreel.Identity.Api;

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth").WithTags("Auth").RequireRateLimiting(OreelRateLimits.Auth);

        auth.MapPost("/register", async (RegisterCommand command, HttpResponse response, RegisterUser handler, CancellationToken ct) =>
            (await handler.HandleAsync(command, ct)).ToHttpResult(session => TypedResults.Created($"{OreelApiRoutes.Prefix}/me", AuthCookies.Write(response, session))));

        auth.MapPost("/login", async (LoginCommand command, HttpResponse response, LoginUser handler, CancellationToken ct) =>
            (await handler.HandleAsync(command, ct)).ToHttpResult(session => TypedResults.Ok(AuthCookies.Write(response, session))));

        auth.MapPost("/refresh", async (HttpRequest request, HttpResponse response, RefreshSession handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(AuthCookies.ReadRefreshToken(request) ?? string.Empty, ct);
            if (result.IsFailure)
            {
                AuthCookies.Clear(response);
            }

            return result.ToHttpResult(session => TypedResults.Ok(AuthCookies.Write(response, session)));
        });

        auth.MapPost("/logout", async (HttpRequest request, HttpResponse response, Logout handler, CancellationToken ct) =>
        {
            if (AuthCookies.ReadRefreshToken(request) is { } refreshToken)
            {
                await handler.HandleAsync(refreshToken, ct);
            }

            AuthCookies.Clear(response);
            return TypedResults.NoContent();
        });

        var me = api.MapGroup("/me").WithTags("Account").RequireAuthorization();

        me.MapGet(string.Empty, async (ICurrentUser user, GetProfile handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.Id, ct)).ToHttpResult(profile => TypedResults.Ok(profile)));

        me.MapPatch(string.Empty, async (UpdateProfileCommand command, ICurrentUser user, UpdateProfile handler, CancellationToken ct) =>
            (await handler.HandleAsync(user.Id, command, ct)).ToHttpResult(profile => TypedResults.Ok(profile)));

        return api;
    }
}
