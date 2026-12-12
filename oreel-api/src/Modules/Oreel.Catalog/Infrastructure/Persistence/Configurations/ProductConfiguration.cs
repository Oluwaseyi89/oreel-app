using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oreel.Catalog.Domain;

namespace Oreel.Catalog.Infrastructure.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Slug).HasMaxLength(160);
        builder.HasIndex(p => p.Slug).IsUnique();
        builder.Property(p => p.Name).HasMaxLength(160);
        builder.Property(p => p.Silhouette).HasMaxLength(32);
        builder.Property(p => p.Description).HasMaxLength(4000);
        builder.Property(p => p.Details);
        builder.Property(p => p.ShippingClass).HasConversion<string>().HasMaxLength(16);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(16);
        builder.HasIndex(p => new { p.Status, p.CategoryId });
        builder.HasIndex(p => p.FromPriceCents);

        builder.HasOne<Brand>().WithMany().HasForeignKey(p => p.BrandId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Category>().WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);

        builder.OwnsMany(p => p.Colors, colors => colors.ToJson());
        builder.Navigation(p => p.Colors).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(p => p.Variants).WithOne().HasForeignKey(v => v.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Variants).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(p => p.Sizes);
        builder.Ignore(p => p.Rating);
    }
}
