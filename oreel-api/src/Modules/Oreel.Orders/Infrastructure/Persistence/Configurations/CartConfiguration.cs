using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oreel.Orders.Domain;

namespace Oreel.Orders.Infrastructure.Configurations;

internal sealed class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.HasIndex(c => c.OwnerId).IsUnique().HasFilter("owner_id IS NOT NULL");
        builder.OwnsMany(c => c.Lines, lines => lines.ToJson());
        builder.Navigation(c => c.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Ignore(c => c.ItemCount);
        builder.Property<uint>("Version").IsRowVersion();
    }
}
