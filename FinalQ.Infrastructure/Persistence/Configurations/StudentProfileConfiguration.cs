using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FinalQ.Domain.Entities;

namespace FinalQ.Infrastructure.Persistence.Configurations;

public class StudentProfileConfiguration : IEntityTypeConfiguration<StudentProfile>
{
    public void Configure(EntityTypeBuilder<StudentProfile> builder)
    {
        builder.Property(x => x.Program).HasMaxLength(100);
        builder.Property(x => x.UiLanguage).HasMaxLength(5);
        builder.Property(x => x.ExplanationLanguage).HasMaxLength(5);
        builder.Property(x => x.QuestionLanguage).HasMaxLength(5);
        builder.HasIndex(x => x.UserId).IsUnique();
        builder.HasOne<User>().WithOne().HasForeignKey<StudentProfile>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
