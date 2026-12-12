using Oreel.SharedKernel;

namespace Oreel.Payments.Contracts;

public sealed record PaymentSucceeded(Guid PaymentId, Guid OrderId) : DomainEvent;

public sealed record PaymentFailed(Guid PaymentId, Guid OrderId, string Reason) : DomainEvent;

public sealed record PaymentRefunded(Guid PaymentId, Guid OrderId) : DomainEvent;
