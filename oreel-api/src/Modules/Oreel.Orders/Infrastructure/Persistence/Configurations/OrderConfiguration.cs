using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oreel.Orders.Domain;

namespace Oreel.Orders.Infrastructure.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();
        builder.Property(o => o.Number).HasMaxLength(16);
        builder.HasIndex(o => o.Number).IsUnique();
        builder.HasIndex(o => new { o.UserId, o.PlacedAt });
        builder.HasIndex(o => new { o.Status, o.PlacedAt });
        builder.Property(o => o.Email).HasMaxLength(254);
        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(24);
        builder.Property(o => o.PaymentMethod).HasConversion<string>().HasMaxLength(16);
        builder.Property(o => o.Currency).HasMaxLength(3);
        builder.Property(o => o.FxRate).HasPrecision(18, 6);
        builder.Property(o => o.Carrier).HasMaxLength(40);
        builder.Property(o => o.TrackingNumber).HasMaxLength(80);

        builder.ComplexProperty(o => o.ShippingAddress, address =>
        {
            address.Property(a => a.FullName).HasMaxLength(120);
            address.Property(a => a.Phone).HasMaxLength(32);
            address.Property(a => a.Line1).HasMaxLength(160);
            address.Property(a => a.Line2).HasMaxLength(160);
            address.Property(a => a.City).HasMaxLength(80);
            address.Property(a => a.Region).HasMaxLength(80);
            address.Property(a => a.PostalCode).HasMaxLength(20);
            address.Property(a => a.Country).HasMaxLength(2);
        });

        builder.OwnsMany(o => o.Lines, lines => lines.ToJson());
        builder.Navigation(o => o.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.OwnsMany(o => o.History, history =>
        {
            history.ToJson();
            history.Property(h => h.Status).HasConversion<string>();
        });
        builder.Navigation(o => o.History).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(o => o.IsTerminal);
        builder.Ignore(o => o.CanBeCancelledByShopper);

        // Payment webhooks and back-office actions can touch an order at the same time.
        builder.Property<uint>("Version").IsRowVersion();
    }
}
