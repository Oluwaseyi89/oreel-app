using Oreel.Identity.Domain;
using Oreel.SharedKernel;

namespace Oreel.Identity.Application;

public sealed class UpdateProfile(IUserRepository users, IIdentityUnitOfWork unitOfWork)
{
    public async Task<Result<UserProfileDto>> HandleAsync(Guid userId, UpdateProfileCommand command, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return IdentityErrors.UserNotFound;
        }

        if (command.DisplayName is not null && user.ChangeDisplayName(command.DisplayName) is { IsFailure: true } nameError)
        {
            return nameError.Error;
        }

        if (command.PreferredCurrency is not null && user.ChangePreferredCurrency(command.PreferredCurrency) is { IsFailure: true } currencyError)
        {
            return currencyError.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return user.ToProfile();
    }
}
