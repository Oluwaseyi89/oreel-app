using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oreel.Catalog.Domain;

namespace Oreel.Catalog.Infrastructure.Configurations;

internal sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.Slug).HasMaxLength(64);
        builder.HasIndex(d => d.Slug).IsUnique();
        builder.Property(d => d.Label).HasMaxLength(64);
        builder.Property(d => d.Tagline).HasMaxLength(160);
        builder.Property(d => d.Silhouette).HasMaxLength(32);
        builder.Property(d => d.Tone).HasMaxLength(9);
        builder.ComplexProperty(d => d.Labels, labels =>
        {
            labels.Property(l => l.Color).HasMaxLength(32);
            labels.Property(l => l.Size).HasMaxLength(32);
            labels.Property(l => l.Details).HasMaxLength(64);
        });
        builder.ComplexProperty(d => d.Returns, returns =>
        {
            returns.Property(r => r.WindowDays);
            returns.Property(r => r.Note).HasMaxLength(160);
        });
    }
}
