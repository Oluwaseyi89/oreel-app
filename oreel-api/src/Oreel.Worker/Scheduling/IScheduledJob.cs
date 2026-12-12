namespace Oreel.Worker.Scheduling;

/// <summary>One unit of background work. Resolved in a fresh scope for every run.</summary>
public interface IScheduledJob
{
    /// <returns>How many items the run processed, for logging.</returns>
    Task<int> RunAsync(CancellationToken cancellationToken);
}

/// <summary>How often <typeparamref name="TJob"/> runs.</summary>
public sealed record JobSchedule<TJob>(TimeSpan Interval) where TJob : IScheduledJob;
