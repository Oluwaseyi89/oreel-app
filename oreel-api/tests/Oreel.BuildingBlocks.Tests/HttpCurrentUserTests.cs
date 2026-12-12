using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Oreel.Common.Security;

namespace Oreel.BuildingBlocks.Tests;

public class HttpCurrentUserTests
{
    private static HttpCurrentUser For(params Claim[] claims)
    {
        var identity = claims.Length == 0 ? new ClaimsIdentity() : new ClaimsIdentity(claims, "test", OreelClaims.Name, OreelClaims.Role);
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        return new HttpCurrentUser(new HttpContextAccessor { HttpContext = context });
    }

    [Fact]
    public void Reads_identity_from_token_claims()
    {
        var id = Guid.CreateVersion7();
        var user = For(
            new Claim(OreelClaims.Subject, id.ToString()),
            new Claim(OreelClaims.Email, "ada@oreel.test"),
            new Claim(OreelClaims.Name, "Ada"),
            new Claim(OreelClaims.Handle, "ada"),
            new Claim(OreelClaims.Role, OreelRoles.Admin));

        Assert.True(user.IsAuthenticated);
        Assert.Equal(id, user.Id);
        Assert.Equal("ada@oreel.test", user.Email);
        Assert.Equal("Ada", user.DisplayName);
        Assert.Equal("ada", user.Handle);
        Assert.True(user.IsAdmin);
    }

    [Fact]
    public void Anonymous_user_has_no_id()
    {
        var user = For();

        Assert.False(user.IsAuthenticated);
        Assert.Null(user.IdOrNull);
        Assert.Throws<InvalidOperationException>(() => user.Id);
    }
}
