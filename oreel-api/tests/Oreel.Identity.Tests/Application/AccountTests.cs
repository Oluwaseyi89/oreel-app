using Oreel.Identity.Application;

namespace Oreel.Identity.Tests.Application;

public class AccountTests
{
    private readonly IdentityHarness _h = new();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task<Oreel.SharedKernel.Result<AuthResponse>> RegisterAda(string email = "ada@oreel.test") =>
        _h.Register.HandleAsync(new RegisterCommand(email, "s3cret-pass", "Ada Obi"), Ct);

    [Fact]
    public async Task Registering_returns_a_session_and_profile()
    {
        var result = await RegisterAda();

        Assert.True(result.IsSuccess);
        Assert.StartsWith("access-for-", result.Value.AccessToken);
        Assert.False(string.IsNullOrEmpty(result.Value.RefreshToken));
        Assert.Equal("ada-obi", result.Value.User.Handle);
        Assert.Equal(["customer"], result.Value.User.Roles);
        Assert.Equal("hashed:s3cret-pass", _h.Store.Users.Single().PasswordHash);
    }

    [Fact]
    public async Task Refresh_tokens_are_stored_hashed()
    {
        var result = await RegisterAda();

        var stored = Assert.Single(_h.Store.Tokens);
        Assert.NotEqual(result.Value.RefreshToken, stored.TokenHash);
        Assert.Equal(RefreshTokenSecret.Hash(result.Value.RefreshToken), stored.TokenHash);
    }

    [Theory]
    [InlineData("short1")]
    [InlineData("lettersonly")]
    [InlineData("1234567890")]
    public async Task Weak_passwords_are_rejected(string password)
    {
        var result = await _h.Register.HandleAsync(new RegisterCommand("ada@oreel.test", password, "Ada"), Ct);

        Assert.Equal("identity.password_weak", result.Error.Code);
    }

    [Fact]
    public async Task Email_can_only_register_once_case_insensitively()
    {
        await RegisterAda();

        var result = await RegisterAda("ADA@oreel.test");

        Assert.Equal("identity.email_taken", result.Error.Code);
    }

    [Fact]
    public async Task Handles_are_made_unique()
    {
        await RegisterAda();

        var second = await _h.Register.HandleAsync(new RegisterCommand("ada2@oreel.test", "s3cret-pass", "Ada Obi"), Ct);

        Assert.NotEqual("ada-obi", second.Value.User.Handle);
        Assert.StartsWith("ada-obi-", second.Value.User.Handle);
    }

    [Fact]
    public async Task Configured_admin_emails_get_the_admin_role()
    {
        var result = await _h.Register.HandleAsync(new RegisterCommand("Boss@oreel.test", "s3cret-pass", "Boss"), Ct);

        Assert.Contains("admin", result.Value.User.Roles);
    }

    [Fact]
    public async Task Login_with_wrong_password_is_unauthorized()
    {
        await RegisterAda();

        var result = await _h.Login.HandleAsync(new LoginCommand("ada@oreel.test", "wrong-pass1"), Ct);

        Assert.Equal("identity.credentials_invalid", result.Error.Code);
    }

    [Fact]
    public async Task Login_for_unknown_email_gives_the_same_error()
    {
        var result = await _h.Login.HandleAsync(new LoginCommand("nobody@oreel.test", "s3cret-pass"), Ct);

        Assert.Equal("identity.credentials_invalid", result.Error.Code);
    }

    [Fact]
    public async Task Login_succeeds_with_any_email_casing()
    {
        await RegisterAda();

        var result = await _h.Login.HandleAsync(new LoginCommand("Ada@Oreel.Test", "s3cret-pass"), Ct);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Refresh_rotates_the_token()
    {
        var first = (await RegisterAda()).Value;

        var refreshed = await _h.Refresh.HandleAsync(first.RefreshToken, Ct);

        Assert.True(refreshed.IsSuccess);
        Assert.NotEqual(first.RefreshToken, refreshed.Value.RefreshToken);
        Assert.Equal(1, _h.Store.Tokens.Count(t => t.IsActive(_h.Clock.UtcNow)));
    }

    [Fact]
    public async Task Reusing_a_rotated_token_revokes_the_whole_family()
    {
        var first = (await RegisterAda()).Value;
        var second = (await _h.Refresh.HandleAsync(first.RefreshToken, Ct)).Value;

        var replay = await _h.Refresh.HandleAsync(first.RefreshToken, Ct);

        Assert.Equal("identity.refresh_token_invalid", replay.Error.Code);
        Assert.Equal("identity.refresh_token_invalid", (await _h.Refresh.HandleAsync(second.RefreshToken, Ct)).Error.Code);
    }

    [Fact]
    public async Task Expired_refresh_token_is_rejected()
    {
        var first = (await RegisterAda()).Value;
        _h.Clock.UtcNow = _h.Clock.UtcNow.AddDays(_h.Options.RefreshTokenDays + 1);

        var result = await _h.Refresh.HandleAsync(first.RefreshToken, Ct);

        Assert.Equal("identity.refresh_token_invalid", result.Error.Code);
    }

    [Fact]
    public async Task Logout_revokes_the_session()
    {
        var first = (await RegisterAda()).Value;

        await _h.Logout.HandleAsync(first.RefreshToken, Ct);

        Assert.Equal("identity.refresh_token_invalid", (await _h.Refresh.HandleAsync(first.RefreshToken, Ct)).Error.Code);
    }

    [Fact]
    public async Task Profile_can_change_name_and_currency()
    {
        var ada = (await RegisterAda()).Value.User;

        var updated = await _h.UpdateProfile.HandleAsync(ada.Id, new UpdateProfileCommand("Ada O.", "gbp"), Ct);

        Assert.Equal("Ada O.", updated.Value.DisplayName);
        Assert.Equal("GBP", updated.Value.PreferredCurrency);
        Assert.Equal("GBP", (await _h.Profile.HandleAsync(ada.Id, Ct)).Value.PreferredCurrency);
    }

    [Fact]
    public async Task Unsupported_currency_is_rejected()
    {
        var ada = (await RegisterAda()).Value.User;

        var result = await _h.UpdateProfile.HandleAsync(ada.Id, new UpdateProfileCommand(null, "JPY"), Ct);

        Assert.Equal("identity.currency_unsupported", result.Error.Code);
    }
}
