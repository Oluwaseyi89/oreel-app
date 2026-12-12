using Oreel.Identity.Domain;

namespace Oreel.Identity.Application;

public interface IUserRepository
{
    /// <param name="email">An email already normalised with <see cref="User.NormalizeEmail"/>.</param>
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken);

    Task<bool> HandleExistsAsync(string handle, CancellationToken cancellationToken);

    void Add(User user);
}
