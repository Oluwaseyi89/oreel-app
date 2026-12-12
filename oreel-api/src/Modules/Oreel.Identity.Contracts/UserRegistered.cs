using Oreel.SharedKernel;

namespace Oreel.Identity.Contracts;

/// <summary>Raised when a shopper creates an account (e.g. to send a welcome email).</summary>
public sealed record UserRegistered(Guid UserId, string Email, string DisplayName) : DomainEvent;
