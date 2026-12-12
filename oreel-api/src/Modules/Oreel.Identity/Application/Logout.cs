using Oreel.SharedKernel;

namespace Oreel.Identity.Application;

public sealed class Logout(IRefreshTokenRepository tokens, IIdentityUnitOfWork unitOfWork, IClock clock)
{
    /// <summary>Ends the session the refresh token belongs to. Unknown tokens are ignored.</summary>
    public async Task HandleAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var token = await tokens.FindByHashAsync(RefreshTokenSecret.Hash(refreshToken ?? string.Empty), cancellationToken);
        if (token is null)
        {
            return;
        }

        foreach (var member in await tokens.GetFamilyAsync(token.FamilyId, cancellationToken))
        {
            member.Revoke(clock.UtcNow);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
