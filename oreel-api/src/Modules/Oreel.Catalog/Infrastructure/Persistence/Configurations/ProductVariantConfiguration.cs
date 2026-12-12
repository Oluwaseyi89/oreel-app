using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oreel.Catalog.Domain;

namespace Oreel.Catalog.Infrastructure.Configurations;

internal sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.ToTable("product_variants", table =>
        {
            table.HasCheckConstraint("ck_product_variants_reserved", "reserved >= 0 AND reserved <= stock_on_hand");
            table.HasCheckConstraint("ck_product_variants_price", "price_cents > 0");
        });
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).ValueGeneratedNever();
        builder.Property(v => v.Sku).HasMaxLength(64);
        builder.HasIndex(v => v.Sku).IsUnique();
        builder.Property(v => v.ColorName).HasMaxLength(64);
        builder.Property(v => v.Size).HasMaxLength(32);
        builder.HasIndex(v => new { v.ProductId, v.ColorName, v.Size }).IsUnique();

        // PostgreSQL's xmin system column guards stock edits against concurrent reservations.
        builder.Property<uint>("Version").IsRowVersion();

        builder.Ignore(v => v.Available);
        builder.Ignore(v => v.IsOnSale);
    }
}
