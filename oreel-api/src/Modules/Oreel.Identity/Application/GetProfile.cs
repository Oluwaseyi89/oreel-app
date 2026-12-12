using Oreel.Identity.Domain;
using Oreel.SharedKernel;

namespace Oreel.Identity.Application;

public sealed class GetProfile(IUserRepository users)
{
    public async Task<Result<UserProfileDto>> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        return user is null ? IdentityErrors.UserNotFound : user.ToProfile();
    }
}
