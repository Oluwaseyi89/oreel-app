using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Oreel.Social.Domain;

namespace Oreel.Social.Infrastructure.Configurations;

internal sealed class PickSaveConfiguration : IEntityTypeConfiguration<PickSave>
{
    public void Configure(EntityTypeBuilder<PickSave> builder)
    {
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.HasIndex(s => new { s.PickId, s.UserId }).IsUnique();
        builder.HasIndex(s => s.UserId);
        builder.HasOne<Pick>().WithMany().HasForeignKey(s => s.PickId).OnDelete(DeleteBehavior.Cascade);
    }
}
