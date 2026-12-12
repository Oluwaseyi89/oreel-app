using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Oreel.Common.Http;
using Oreel.Common.Security;
using Oreel.Identity.Application;

namespace Oreel.Identity.Api;

public sealed record RefreshRequest(string RefreshToken);

public static class IdentityEndpoints
{
    public static IEndpointRouteBuilder MapIdentityEndpoints(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth").WithTags("Auth").RequireRateLimiting(OreelRateLimits.Auth);

        auth.MapPost("/register", async (RegisterCommand command, RegisterUser handler, CancellationToken ct) =>
            (await handler.HandleAsync(command, ct)).ToHttpResult(session => TypedResults.Created("/api/me", session)));

        auth.MapPost("/login", async (LoginCommand command, LoginUser handler, CancellationToken ct) =>
            (await handler.HandleAsync(command, ct)).ToHttpResult(session => TypedResults.Ok(session)));

        auth.MapPost("/refresh", async (RefreshRequest request, RefreshSession handler, CancellationToken ct) =>
            (await handler.HandleAsync(request.RefreshToken, ct)).ToHttpResult(session => TypedResults.Ok(session)));

        auth.MapPost("/logout", async (RefreshRequest request, Logout handler, CancellationToken ct) =>
        {
            await handler.HandleAsync(request.RefreshToken, ct);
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
