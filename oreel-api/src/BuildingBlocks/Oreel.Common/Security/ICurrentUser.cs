namespace Oreel.Common.Security;

/// <summary>The signed-in shopper making the current request, if any.</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>The user's id; throws when the request is anonymous.</summary>
    Guid Id { get; }

    Guid? IdOrNull { get; }
    string? Email { get; }
    string? DisplayName { get; }
    string? Handle { get; }
    bool IsAdmin { get; }
}
