using Microsoft.Extensions.Options;
using Oreel.Identity.Application;
using Oreel.Identity.Domain;
using Oreel.SharedKernel;

namespace Oreel.Identity.Tests.Application;

internal sealed class MutableClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = now;
}

internal sealed class InMemoryIdentityStore : IUserRepository, IRefreshTokenRepository, IIdentityUnitOfWork
{
    public List<User> Users { get; } = [];
    public List<RefreshToken> Tokens { get; } = [];
    public int Saves { get; private set; }

    public Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Email == email));

    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Id == id));

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken) =>
        Task.FromResult(Users.Any(u => u.Email == email));

    public Task<bool> HandleExistsAsync(string handle, CancellationToken cancellationToken) =>
        Task.FromResult(Users.Any(u => u.Handle == handle));

    public void Add(User user) => Users.Add(user);

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(Tokens.FirstOrDefault(t => t.TokenHash == tokenHash));

    public Task<IReadOnlyList<RefreshToken>> GetFamilyAsync(Guid familyId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RefreshToken>>(Tokens.Where(t => t.FamilyId == familyId).ToList());

    public void Add(RefreshToken token) => Tokens.Add(token);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        Saves++;
        return Task.CompletedTask;
    }
}

/// <summary>Reversible "hash" so tests stay fast; the real hasher is tested separately.</summary>
internal sealed class FakePasswordHasher : IPasswordHasher
{
    public string Hash(string password) => $"hashed:{password}";

    public bool Verify(string hash, string password) => hash == Hash(password);
}

internal sealed class FakeAccessTokenIssuer(IClock clock) : IAccessTokenIssuer
{
    public AccessToken Issue(User user) => new($"access-for-{user.Id}", clock.UtcNow.AddMinutes(15));
}

internal sealed class IdentityHarness
{
    public MutableClock Clock { get; } = new(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));
    public InMemoryIdentityStore Store { get; } = new();
    public AccountOptions Options { get; } = new() { AdminEmails = ["boss@oreel.test"] };

    private SessionIssuer Sessions => new(Store, new FakeAccessTokenIssuer(Clock), Clock, Microsoft.Extensions.Options.Options.Create(Options));

    public RegisterUser Register => new(Store, Store, new FakePasswordHasher(), new HandleGenerator(Store), Sessions, Microsoft.Extensions.Options.Options.Create(Options));
    public LoginUser Login => new(Store, Store, new FakePasswordHasher(), Sessions);
    public RefreshSession Refresh => new(Store, Store, Store, Sessions, Clock);
    public Logout Logout => new(Store, Store, Clock);
    public GetProfile Profile => new(Store);
    public UpdateProfile UpdateProfile => new(Store, Store);
}
