namespace Oreel.Persistence;

/// <summary>A module database whose schema is owned by its EF migrations.</summary>
public interface IModuleDatabase
{
    string Schema { get; }

    Task MigrateAsync(CancellationToken cancellationToken);
}
