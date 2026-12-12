using Oreel.SharedKernel;

namespace Oreel.Catalog.Tests.Domain;

internal sealed class FixedClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = now;
}
