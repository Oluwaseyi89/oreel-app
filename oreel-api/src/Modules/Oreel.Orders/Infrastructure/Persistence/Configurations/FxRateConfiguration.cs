using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Oreel.Orders.Infrastructure.Configurations;

internal sealed class FxRateConfiguration : IEntityTypeConfiguration<FxRateRecord>
{
    public void Configure(EntityTypeBuilder<FxRateRecord> builder)
    {
        builder.ToTable("fx_rates");
        builder.HasKey(r => r.Currency);
        builder.Property(r => r.Currency).HasMaxLength(3);
        builder.Property(r => r.RatePerUsd).HasPrecision(18, 6);
    }
}
