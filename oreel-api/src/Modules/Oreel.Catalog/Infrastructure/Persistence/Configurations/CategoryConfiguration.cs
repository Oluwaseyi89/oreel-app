using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oreel.Catalog.Domain;

namespace Oreel.Catalog.Infrastructure.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Slug).HasMaxLength(64);
        builder.HasIndex(c => c.Slug).IsUnique();
        builder.Property(c => c.Label).HasMaxLength(64);
        builder.Property(c => c.Silhouette).HasMaxLength(32);
        builder.Property(c => c.Tone).HasMaxLength(9);
        builder.HasOne<Department>().WithMany().HasForeignKey(c => c.DepartmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
