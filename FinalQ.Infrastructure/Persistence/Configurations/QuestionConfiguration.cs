using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FinalQ.Domain.Entities;

namespace FinalQ.Infrastructure.Persistence.Configurations;

public class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.Property(x => x.Text).IsRequired();
        builder.Property(x => x.CorrectAnswer).IsRequired();
        builder.Property(x => x.ReportReason).HasMaxLength(500);
        builder.HasIndex(x => new { x.OwnerId, x.LectureId });
        builder.HasIndex(x => x.SlideId);
        builder.HasOne<Lecture>().WithMany().HasForeignKey(x => x.LectureId).OnDelete(DeleteBehavior.Cascade);
        // NoAction: SQL Server rejects a second cascade path from Lecture.
        builder.HasOne<Slide>().WithMany().HasForeignKey(x => x.SlideId).OnDelete(DeleteBehavior.NoAction);
    }
}
