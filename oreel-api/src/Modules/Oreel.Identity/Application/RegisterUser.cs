using Microsoft.Extensions.Options;
using Oreel.Identity.Domain;
using Oreel.SharedKernel;

namespace Oreel.Identity.Application;

public sealed class RegisterUser(
    IUserRepository users,
    IIdentityUnitOfWork unitOfWork,
    IPasswordHasher hasher,
    HandleGenerator handles,
    SessionIssuer sessions,
    IOptions<AccountOptions> options)
{
    public async Task<Result<AuthResponse>> HandleAsync(RegisterCommand command, CancellationToken cancellationToken)
    {
        var password = PasswordPolicy.Validate(command.Password);
        if (password.IsFailure)
        {
            return password.Error;
        }

        var email = User.NormalizeEmail(command.Email ?? string.Empty);
        if (await users.EmailExistsAsync(email, cancellationToken))
        {
            return IdentityErrors.EmailTaken;
        }

        var isAdmin = options.Value.AdminEmails.Any(admin => User.NormalizeEmail(admin) == email);
        string[] roles = isAdmin ? [Roles.Customer, Roles.Admin] : [Roles.Customer];
        var handle = await handles.GenerateAsync(command.DisplayName ?? string.Empty, cancellationToken);

        var registered = User.Register(email, command.DisplayName ?? string.Empty, handle, hasher.Hash(command.Password), roles);
        if (registered.IsFailure)
        {
            return registered.Error;
        }

        users.Add(registered.Value);
        var session = sessions.Start(registered.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return session;
    }
}
