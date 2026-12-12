using Oreel.SharedKernel;

namespace Oreel.Identity.Domain;

public static class IdentityErrors
{
    public static readonly Error EmailInvalid = Error.Validation("identity.email_invalid", "Enter a valid email address.");
    public static readonly Error DisplayNameRequired = Error.Validation("identity.display_name_required", "Tell us what to call you.");
    public static readonly Error PasswordWeak = Error.Validation("identity.password_weak", "Use at least 8 characters with a letter and a number.");
    public static readonly Error CurrencyUnsupported = Error.Validation("identity.currency_unsupported", "Choose USD, NGN, EUR or GBP.");
    public static readonly Error EmailTaken = Error.Conflict("identity.email_taken", "An account with that email already exists.");
    public static readonly Error CredentialsInvalid = Error.Unauthorized("identity.credentials_invalid", "Email or password is incorrect.");
    public static readonly Error RefreshTokenInvalid = Error.Unauthorized("identity.refresh_token_invalid", "Your session has expired. Please sign in again.");
    public static readonly Error UserNotFound = Error.NotFound("identity.user_not_found", "No such account.");
}
