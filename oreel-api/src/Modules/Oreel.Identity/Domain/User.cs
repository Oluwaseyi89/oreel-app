using System.Net.Mail;
using Oreel.Identity.Contracts;
using Oreel.SharedKernel;

namespace Oreel.Identity.Domain;

public sealed class User : AggregateRoot
{
    private User() { }

    public string Email { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;

    /// <summary>Public, URL-safe name shown on picks (e.g. @ada-obi).</summary>
    public string Handle { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;
    public List<string> Roles { get; private set; } = [];
    public string PreferredCurrency { get; private set; } = Currencies.Base;

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static Result<User> Register(string email, string displayName, string handle, string passwordHash, IEnumerable<string> roles)
    {
        var normalized = NormalizeEmail(email);
        if (!MailAddress.TryCreate(normalized, out var address) || address.Address != normalized || !address.Host.Contains('.'))
        {
            return IdentityErrors.EmailInvalid;
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            return IdentityErrors.DisplayNameRequired;
        }

        var user = new User
        {
            Email = normalized,
            DisplayName = displayName.Trim(),
            Handle = handle,
            PasswordHash = passwordHash,
            Roles = roles.Distinct().ToList(),
        };
        user.Raise(new UserRegistered(user.Id, user.Email, user.DisplayName));
        return user;
    }

    public Result ChangeDisplayName(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return IdentityErrors.DisplayNameRequired;
        }

        DisplayName = displayName.Trim();
        MarkUpdated();
        return Result.Success();
    }

    public Result ChangePreferredCurrency(string currency)
    {
        if (!Currencies.IsSupported(currency))
        {
            return IdentityErrors.CurrencyUnsupported;
        }

        PreferredCurrency = Currencies.Normalize(currency);
        MarkUpdated();
        return Result.Success();
    }
}
