using Oreel.SharedKernel;

namespace Oreel.SharedKernel.Tests;

public class AggregateRootTests
{
    private sealed record SomethingHappened(string What) : DomainEvent;

    private sealed class Thing : AggregateRoot
    {
        public void DoIt() => Raise(new SomethingHappened("it"));
    }

    [Fact]
    public void Raised_events_are_collected_until_cleared()
    {
        var thing = new Thing();
        thing.DoIt();

        var evt = Assert.Single(thing.DomainEvents);
        Assert.NotEqual(Guid.Empty, evt.EventId);

        thing.ClearDomainEvents();
        Assert.Empty(thing.DomainEvents);
    }

    [Fact]
    public void Entities_get_time_ordered_v7_ids()
    {
        // v7 ids are ordered by millisecond timestamp; ids from the same millisecond may tie-break randomly.
        var first = new Thing();
        Thread.Sleep(2);
        var second = new Thing();

        Assert.Equal(7, first.Id.Version);
        Assert.True(first.Id.CompareTo(second.Id) < 0);
    }
}
