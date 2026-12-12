using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oreel.Payments.Domain;

namespace Oreel.Payments.Infrastructure.Configurations;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.HasIndex(p => p.OrderId);
        builder.Property(p => p.OrderNumber).HasMaxLength(16);
        builder.Property(p => p.Email).HasMaxLength(254);
        builder.Property(p => p.Provider).HasMaxLength(32);
        builder.Property(p => p.ProviderReference).HasMaxLength(100);
        builder.HasIndex(p => new { p.Provider, p.ProviderReference }).IsUnique();
        builder.Property(p => p.Method).HasConversion<string>().HasMaxLength(16);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(16);
        builder.Property(p => p.Currency).HasMaxLength(3);
        builder.Property(p => p.FailureReason).HasMaxLength(300);
        builder.Property<uint>("Version").IsRowVersion();
    }
}
