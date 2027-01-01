using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FinalQ.Domain.Entities;

namespace FinalQ.Infrastructure.Persistence.Configurations;

public class SlideInsightConfiguration : IEntityTypeConfiguration<SlideInsight>
{
    public void Configure(EntityTypeBuilder<SlideInsight> builder)
    {
        builder.Property(x => x.Language).IsRequired().HasMaxLength(5);
        builder.HasIndex(x => new { x.SlideId, x.Language }).IsUnique();
        builder.HasOne<Slide>().WithMany().HasForeignKey(x => x.SlideId).OnDelete(DeleteBehavior.Cascade);
    }
}
