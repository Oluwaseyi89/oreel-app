using Oreel.Identity.Domain;
using Oreel.SharedKernel;

namespace Oreel.Identity.Application;

public sealed class LoginUser(IUserRepository users, IIdentityUnitOfWork unitOfWork, IPasswordHasher hasher, SessionIssuer sessions)
{
    // A real hash, verified against when the email is unknown so both failures cost the same.
    private static string? _decoyHash;

    public async Task<Result<AuthResponse>> HandleAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(User.NormalizeEmail(command.Email ?? string.Empty), cancellationToken);
        var valid = hasher.Verify(user?.PasswordHash ?? (_decoyHash ??= hasher.Hash("decoy-password-1")), command.Password ?? string.Empty);
        if (user is null || !valid)
        {
            return IdentityErrors.CredentialsInvalid;
        }

        var session = sessions.Start(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return session;
    }
}
