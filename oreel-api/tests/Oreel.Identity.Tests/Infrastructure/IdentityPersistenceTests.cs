using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oreel.Identity.Application;
using Oreel.Identity.Infrastructure;

namespace Oreel.Identity.Tests.Infrastructure;

public class IdentityPersistenceTests(IdentityDatabaseFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static string UniqueEmail() => $"user-{Guid.NewGuid():N}@oreel.test";

    [Fact]
    public async Task Migrations_cover_the_whole_model()
    {
        await using var scope = fixture.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync(Ct));
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Register_login_refresh_and_logout_against_the_database()
    {
        var email = UniqueEmail();
        AuthResponse registered;
        await using (var scope = fixture.CreateScope())
        {
            registered = (await scope.ServiceProvider.GetRequiredService<RegisterUser>()
                .HandleAsync(new RegisterCommand(email, "s3cret-pass", "Ngozi A"), Ct)).Value;
        }

        await using (var scope = fixture.CreateScope())
        {
            var login = await scope.ServiceProvider.GetRequiredService<LoginUser>()
                .HandleAsync(new LoginCommand(email.ToUpperInvariant(), "s3cret-pass"), Ct);
            Assert.True(login.IsSuccess);
            Assert.Equal(registered.User.Id, login.Value.User.Id);
        }

        AuthResponse refreshed;
        await using (var scope = fixture.CreateScope())
        {
            refreshed = (await scope.ServiceProvider.GetRequiredService<RefreshSession>().HandleAsync(registered.RefreshToken, Ct)).Value;
        }

        await using (var scope = fixture.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<Logout>().HandleAsync(refreshed.RefreshToken, Ct);
            var after = await scope.ServiceProvider.GetRequiredService<RefreshSession>().HandleAsync(refreshed.RefreshToken, Ct);
            Assert.Equal("identity.refresh_token_invalid", after.Error.Code);
        }
    }

    [Fact]
    public async Task Email_uniqueness_is_enforced()
    {
        var email = UniqueEmail();
        await using var scope = fixture.CreateScope();
        var register = scope.ServiceProvider.GetRequiredService<RegisterUser>();
        await register.HandleAsync(new RegisterCommand(email, "s3cret-pass", "One"), Ct);

        var again = await register.HandleAsync(new RegisterCommand(email, "s3cret-pass", "Two"), Ct);

        Assert.Equal("identity.email_taken", again.Error.Code);
    }

    [Fact]
    public async Task Roles_and_preferences_persist()
    {
        await using var scope = fixture.CreateScope();
        var boss = (await scope.ServiceProvider.GetRequiredService<RegisterUser>()
            .HandleAsync(new RegisterCommand("boss@oreel.test", "s3cret-pass", "Boss"), Ct)).Value;
        await scope.ServiceProvider.GetRequiredService<UpdateProfile>()
            .HandleAsync(boss.User.Id, new UpdateProfileCommand(null, "NGN"), Ct);

        await using var check = fixture.CreateScope();
        var profile = (await check.ServiceProvider.GetRequiredService<GetProfile>().HandleAsync(boss.User.Id, Ct)).Value;
        Assert.Equal(["customer", "admin"], profile.Roles);
        Assert.Equal("NGN", profile.PreferredCurrency);
    }
}
