namespace Oreel.Identity.Application;

public sealed class AccountOptions
{
    public const string Section = "Identity";

    /// <summary>Emails that receive the admin role when they register (bootstrap for the back office).</summary>
    public List<string> AdminEmails { get; set; } = [];

    public int RefreshTokenDays { get; set; } = 30;
}
