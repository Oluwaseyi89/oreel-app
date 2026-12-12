using Oreel.SharedKernel;

namespace Oreel.Reviews.Contracts;

/// <summary>Raised when a shopper reviews a product, so the catalog can refresh its rating summary.</summary>
public sealed record ReviewSubmitted(Guid ReviewId, Guid ProductId, int Rating) : DomainEvent;
