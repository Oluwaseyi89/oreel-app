using Oreel.Identity.Domain;
using Oreel.SharedKernel;

namespace Oreel.Identity.Application;

public sealed class RefreshSession(
    IRefreshTokenRepository tokens,
    IUserRepository users,
    IIdentityUnitOfWork unitOfWork,
    SessionIssuer sessions,
    IClock clock)
{
    public async Task<Result<AuthResponse>> HandleAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var token = await tokens.FindByHashAsync(RefreshTokenSecret.Hash(refreshToken ?? string.Empty), cancellationToken);
        if (token is null)
        {
            return IdentityErrors.RefreshTokenInvalid;
        }

        if (token.RevokedAt is not null)
        {
            // A rotated token was presented again: assume it leaked and end every session in its family.
            foreach (var member in await tokens.GetFamilyAsync(token.FamilyId, cancellationToken))
            {
                member.Revoke(clock.UtcNow);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return IdentityErrors.RefreshTokenInvalid;
        }

        var user = await users.FindByIdAsync(token.UserId, cancellationToken);
        if (!token.IsActive(clock.UtcNow) || user is null)
        {
            return IdentityErrors.RefreshTokenInvalid;
        }

        var session = sessions.Rotate(user, token);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return session;
    }
}
