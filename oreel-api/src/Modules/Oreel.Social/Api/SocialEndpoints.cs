using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Oreel.Common.Http;
using Oreel.Common.Paging;
using Oreel.Common.Security;
using Oreel.Social.Application;
using Oreel.Social.Domain;

namespace Oreel.Social.Api;

public static class SocialEndpoints
{
    public static IEndpointRouteBuilder MapSocialEndpoints(this IEndpointRouteBuilder api)
    {
        var picks = api.MapGroup("/picks").WithTags("Picks");

        picks.MapGet(string.Empty, async (int? page, int? pageSize, ICurrentUser user, PickQueries queries, CancellationToken ct) =>
            TypedResults.Ok(await queries.ListAsync(PageRequest.Create(page, pageSize), user.IdOrNull, ct)));

        picks.MapGet("/{slug}", async (string slug, ICurrentUser user, PickQueries queries, CancellationToken ct) =>
            (await queries.GetAsync(slug, user.IdOrNull, ct)).ToHttpResult(pick => TypedResults.Ok(pick)));

        picks.MapPost(string.Empty, async (CreatePickCommand command, ICurrentUser user, CreatePick handler, CancellationToken ct) =>
            {
                var curator = new Curator(user.Id, user.DisplayName ?? "Oreel shopper", user.Handle ?? "shopper");
                return (await handler.HandleAsync(curator, command, ct))
                    .ToHttpResult(pick => TypedResults.Created($"{OreelApiRoutes.Prefix}/picks/{pick.Slug}", pick));
            })
            .RequireAuthorization();

        picks.MapPut("/{slug}/save", async (string slug, ICurrentUser user, SavePick handler, CancellationToken ct) =>
            (await handler.SaveAsync(slug, user.Id, ct)).ToHttpResult(() => TypedResults.NoContent()))
            .RequireAuthorization();

        picks.MapDelete("/{slug}/save", async (string slug, ICurrentUser user, SavePick handler, CancellationToken ct) =>
            (await handler.UnsaveAsync(slug, user.Id, ct)).ToHttpResult(() => TypedResults.NoContent()))
            .RequireAuthorization();

        var wishlist = api.MapGroup("/me/wishlist").WithTags("Wishlist").RequireAuthorization();

        wishlist.MapGet(string.Empty, async (ICurrentUser user, Wishlist handler, CancellationToken ct) =>
            TypedResults.Ok(await handler.ListAsync(user.Id, ct)));

        wishlist.MapPut("/{productSlug}", async (string productSlug, ICurrentUser user, Wishlist handler, CancellationToken ct) =>
            (await handler.AddAsync(user.Id, productSlug, ct)).ToHttpResult(() => TypedResults.NoContent()));

        wishlist.MapDelete("/{productSlug}", async (string productSlug, ICurrentUser user, Wishlist handler, CancellationToken ct) =>
            (await handler.RemoveAsync(user.Id, productSlug, ct)).ToHttpResult(() => TypedResults.NoContent()));

        return api;
    }
}
