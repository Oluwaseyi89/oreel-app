using Oreel.Identity.Domain;
using Oreel.SharedKernel;

namespace Oreel.Identity.Application;

public static class PasswordPolicy
{
    public const int MinimumLength = 8;

    public static Result Validate(string? password) =>
        password is { Length: >= MinimumLength } && password.Any(char.IsLetter) && password.Any(char.IsDigit)
            ? Result.Success()
            : IdentityErrors.PasswordWeak;
}
