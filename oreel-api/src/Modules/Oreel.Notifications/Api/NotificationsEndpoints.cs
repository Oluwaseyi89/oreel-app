using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Oreel.Common.Http;
using Oreel.Common.Paging;
using Oreel.Common.Security;
using Oreel.Notifications.Application;

namespace Oreel.Notifications.Api;

public static class NotificationsEndpoints
{
    public static IEndpointRouteBuilder MapNotificationsEndpoints(this IEndpointRouteBuilder api)
    {
        var inbox = api.MapGroup("/me/notifications").WithTags("Notifications").RequireAuthorization();

        inbox.MapGet(string.Empty, async (int? page, int? pageSize, ICurrentUser user, Inbox inbox, CancellationToken ct) =>
            TypedResults.Ok(await inbox.ListAsync(user.Id, PageRequest.Create(page, pageSize), ct)));

        inbox.MapPost("/{id:guid}/read", async (Guid id, ICurrentUser user, Inbox inbox, CancellationToken ct) =>
            (await inbox.MarkReadAsync(id, user.Id, ct)).ToHttpResult(() => TypedResults.NoContent()));

        return api;
    }
}
