using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Oreel.Identity.Application;
using Oreel.Identity.Domain;

namespace Oreel.Identity.Tests.Infrastructure;

public class SecurityServicesTests(IdentityDatabaseFixture fixture)
{
    [Fact]
    public void Password_hashes_verify_only_the_original_password()
    {
        var hasher = fixture.Services.GetRequiredService<IPasswordHasher>();

        var hash = hasher.Hash("s3cret-pass");

        Assert.NotEqual("s3cret-pass", hash);
        Assert.True(hasher.Verify(hash, "s3cret-pass"));
        Assert.False(hasher.Verify(hash, "s3cret-pasS"));
    }

    [Fact]
    public void Malformed_hashes_fail_verification_instead_of_throwing()
    {
        var hasher = fixture.Services.GetRequiredService<IPasswordHasher>();

        Assert.False(hasher.Verify("not-a-hash", "anything1"));
    }

    [Fact]
    public async Task Access_tokens_validate_and_carry_identity_claims()
    {
        var user = User.Register("ada@oreel.test", "Ada", "ada", "hash", [Roles.Customer, Roles.Admin]).Value;
        var token = fixture.Services.GetRequiredService<IAccessTokenIssuer>().Issue(user);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token.Token, new TokenValidationParameters
        {
            ValidIssuer = "oreel-api",
            ValidAudience = "oreel-web",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(IdentityDatabaseFixture.SigningKey)),
        });

        Assert.True(result.IsValid);
        Assert.Equal(user.Id.ToString(), result.Claims[JwtRegisteredClaimNames.Sub]);
        Assert.Equal("ada", result.Claims["handle"]);
        var jwt = new JsonWebToken(token.Token);
        Assert.Equal(["customer", "admin"], jwt.Claims.Where(c => c.Type == "role").Select(c => c.Value));
        Assert.InRange(token.ExpiresAt - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(16));
    }
}
