using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oreel.Social.Domain;

namespace Oreel.Social.Infrastructure.Configurations;

internal sealed class PickConfiguration : IEntityTypeConfiguration<Pick>
{
    public void Configure(EntityTypeBuilder<Pick> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Slug).HasMaxLength(80);
        builder.HasIndex(p => p.Slug).IsUnique();
        builder.Property(p => p.Title).HasMaxLength(120);
        builder.Property(p => p.Mood).HasMaxLength(60);
        builder.Property(p => p.ProductIds);
        builder.ComplexProperty(p => p.Curator, curator =>
        {
            curator.Property(c => c.Name).HasMaxLength(80);
            curator.Property(c => c.Handle).HasMaxLength(40);
        });
        builder.HasIndex(p => new { p.SaveCount, p.CreatedAt });

        // Concurrent saves update SaveCount; xmin turns a lost update into a retryable conflict.
        builder.Property<uint>("Version").IsRowVersion();
    }
}
