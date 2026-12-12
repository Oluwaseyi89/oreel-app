using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oreel.Notifications.Domain;

namespace Oreel.Notifications.Infrastructure.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedNever();
        builder.Property(n => n.Email).HasMaxLength(254);
        builder.Property(n => n.Kind).HasConversion<string>().HasMaxLength(32);
        builder.Property(n => n.Delivery).HasConversion<string>().HasMaxLength(16);
        builder.Property(n => n.Subject).HasMaxLength(200);
        builder.Property(n => n.Body).HasMaxLength(2000);
        builder.Property(n => n.Link).HasMaxLength(200);
        builder.Property(n => n.LastError).HasMaxLength(500);
        builder.Ignore(n => n.IsRead);

        // Inbox: newest first per shopper. Outbox: only rows still awaiting delivery.
        builder.HasIndex(n => new { n.UserId, n.CreatedAt });
        builder.HasIndex(n => n.NextAttemptAt).HasFilter("next_attempt_at IS NOT NULL");
        builder.Property<uint>("Version").IsRowVersion();
    }
}
