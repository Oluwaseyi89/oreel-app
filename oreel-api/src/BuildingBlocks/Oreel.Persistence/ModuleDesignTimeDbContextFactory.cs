using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Oreel.Persistence;

/// <summary>
/// Lets `dotnet ef migrations add` build a module context without starting the API.
/// Reads OREEL_DESIGN_CONNECTION when commands need a live database (e.g. database update).
/// </summary>
public abstract class ModuleDesignTimeDbContextFactory<TContext>(string schema) : IDesignTimeDbContextFactory<TContext>
    where TContext : DbContext
{
    public TContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("OREEL_DESIGN_CONNECTION")
            ?? "Host=localhost;Database=oreel_design;Username=oreel;Password=design-time-only";
        var builder = new DbContextOptionsBuilder<TContext>();
        builder.UseModuleNpgsql(connectionString, schema);
        return Create(builder.Options);
    }

    protected abstract TContext Create(DbContextOptions<TContext> options);
}
