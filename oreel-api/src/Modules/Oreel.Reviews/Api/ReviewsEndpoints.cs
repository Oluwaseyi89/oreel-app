using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Oreel.Common.Http;
using Oreel.Common.Paging;
using Oreel.Common.Security;
using Oreel.Reviews.Application;

namespace Oreel.Reviews.Api;

public static class ReviewsEndpoints
{
    public static IEndpointRouteBuilder MapReviewsEndpoints(this IEndpointRouteBuilder api)
    {
        var reviews = api.MapGroup("/catalog/products/{slug}/reviews").WithTags("Reviews");

        reviews.MapGet(string.Empty, async (string slug, int? page, int? pageSize, ReviewQueries queries, CancellationToken ct) =>
            (await queries.ListAsync(slug, PageRequest.Create(page, pageSize), ct)).ToHttpResult(result => TypedResults.Ok(result)));

        reviews.MapPost(string.Empty, async (string slug, SubmitReviewCommand command, ICurrentUser user, SubmitReview submit, CancellationToken ct) =>
            (await submit.HandleAsync(new ReviewAuthor(user.Id, user.DisplayName ?? string.Empty), slug, command, ct))
                .ToHttpResult(review => TypedResults.Created($"{OreelApiRoutes.Prefix}/catalog/products/{slug}/reviews/{review.Id}", review)))
            .RequireAuthorization();

        return api;
    }
}
