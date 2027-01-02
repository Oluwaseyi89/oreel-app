using Microsoft.EntityFrameworkCore;
using Oreel.Payments.Domain;

namespace Oreel.Payments.Infrastructure;

public sealed class PaymentsDbContext(DbContextOptions<PaymentsDbContext> options) : DbContext(options)
{
    public const string Schema = "oreel_payments";

    public DbSet<Payment> Payments => Set<Payment>();
    internal DbSet<ProcessedWebhook> ProcessedWebhooks => Set<ProcessedWebhook>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PaymentsDbContext).Assembly, type => type.Namespace == typeof(PaymentsDbContext).Namespace + ".Configurations");
    }
}
