using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oreel.Reviews.Domain;

namespace Oreel.Reviews.Infrastructure.Configurations;

internal sealed class ReviewConfiguration : IEntityTypeConfiguration<Review>
{
    public void Configure(EntityTypeBuilder<Review> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        // One review per shopper per product, enforced by the database as well as the use case.
        builder.HasIndex(r => new { r.ProductId, r.UserId }).IsUnique();
        builder.HasIndex(r => new { r.ProductId, r.CreatedAt });

        builder.Property(r => r.Author).HasMaxLength(60);
        builder.Property(r => r.Title).HasMaxLength(Review.MaxTitleLength);
        builder.Property(r => r.Body).HasMaxLength(Review.MaxBodyLength);
        builder.ToTable(t => t.HasCheckConstraint("ck_reviews_rating", "rating BETWEEN 1 AND 5"));
    }
}
