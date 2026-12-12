using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Oreel.Payments.Infrastructure.Configurations;

internal sealed class ProcessedWebhookConfiguration : IEntityTypeConfiguration<ProcessedWebhook>
{
    public void Configure(EntityTypeBuilder<ProcessedWebhook> builder)
    {
        builder.ToTable("processed_webhooks");
        builder.HasKey(w => new { w.Provider, w.EventId });
        builder.Property(w => w.Provider).HasMaxLength(32);
        builder.Property(w => w.EventId).HasMaxLength(120);
    }
}
