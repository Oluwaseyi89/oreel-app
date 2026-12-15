using Microsoft.AspNetCore.Http;

namespace Oreel.Common.Security;

/// <summary>
/// Defence in depth on top of SameSite=Strict cookies: a state-changing request that carries a session
/// cookie must also carry <see cref="OreelCookies.CsrfHeader"/>. Requests without session cookies
/// (guests, payment webhooks) are unaffected.
/// </summary>
public sealed class CsrfHeaderMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (IsUnsafe(context.Request.Method)
            && HasSessionCookie(context.Request)
            && !context.Request.Headers.ContainsKey(OreelCookies.CsrfHeader))
        {
            await Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Request blocked",
                detail: "This request was not sent by the Oreel web app.",
                extensions: new Dictionary<string, object?> { ["code"] = "security.csrf_header_missing" })
                .ExecuteAsync(context);
            return;
        }

        await next(context);
    }

    private static bool IsUnsafe(string method) =>
        !(HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method));

    private static bool HasSessionCookie(HttpRequest request) =>
        request.Cookies.ContainsKey(OreelCookies.AccessToken) || request.Cookies.ContainsKey(OreelCookies.RefreshToken);
}
