using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Oreel.Common.Security;

public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid Id => IdOrNull ?? throw new InvalidOperationException("The request is not authenticated.");

    public Guid? IdOrNull => Guid.TryParse(Principal?.FindFirstValue(OreelClaims.Subject), out var id) ? id : null;

    public string? Email => Principal?.FindFirstValue(OreelClaims.Email);
    public string? DisplayName => Principal?.FindFirstValue(OreelClaims.Name);
    public string? Handle => Principal?.FindFirstValue(OreelClaims.Handle);
    public bool IsAdmin => Principal?.HasClaim(OreelClaims.Role, OreelRoles.Admin) == true;
}
