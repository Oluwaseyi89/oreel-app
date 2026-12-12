using Oreel.Identity.Contracts;
using Oreel.Identity.Domain;

namespace Oreel.Identity.Tests.Domain;

public class UserTests
{
    private static User Ada() => User.Register("  Ada@Oreel.Test ", "Ada Obi", "ada-obi", "hash", [Roles.Customer]).Value;

    [Fact]
    public void Registration_normalises_email_and_raises_event()
    {
        var user = Ada();

        Assert.Equal("ada@oreel.test", user.Email);
        Assert.Equal("USD", user.PreferredCurrency);
        var evt = Assert.IsType<UserRegistered>(Assert.Single(user.DomainEvents));
        Assert.Equal(user.Id, evt.UserId);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("a@")]
    [InlineData("")]
    public void Registration_rejects_invalid_email(string email)
    {
        var result = User.Register(email, "Ada", "ada", "hash", [Roles.Customer]);

        Assert.Equal("identity.email_invalid", result.Error.Code);
    }

    [Fact]
    public void Registration_requires_display_name()
    {
        var result = User.Register("ada@oreel.test", " ", "ada", "hash", [Roles.Customer]);

        Assert.Equal("identity.display_name_required", result.Error.Code);
    }

    [Fact]
    public void Preferred_currency_must_be_supported()
    {
        var user = Ada();

        Assert.True(user.ChangePreferredCurrency("ngn").IsSuccess);
        Assert.Equal("NGN", user.PreferredCurrency);
        Assert.Equal("identity.currency_unsupported", user.ChangePreferredCurrency("JPY").Error.Code);
    }
}
