using Oreel.Identity.Domain;
using Oreel.SharedKernel;

namespace Oreel.Identity.Application;

public sealed class LoginUser(IUserRepository users, IIdentityUnitOfWork unitOfWork, IPasswordHasher hasher, SessionIssuer sessions)
{
    // Verified against when the email is unknown so both failures take similar time.
    private static readonly string DecoyHash = "AQAAAAIAAYagAAAAEJ0k3nq5mD2k8bWw3Xl3o9yKX2f3Jt8l8pVYb9x0YxRrGQ2m0wLwJt9bq8yq0Xk3dA==";

    public async Task<Result<AuthResponse>> HandleAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(User.NormalizeEmail(command.Email ?? string.Empty), cancellationToken);
        var valid = hasher.Verify(user?.PasswordHash ?? DecoyHash, command.Password ?? string.Empty);
        if (user is null || !valid)
        {
            return IdentityErrors.CredentialsInvalid;
        }

        var session = sessions.Start(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return session;
    }
}
