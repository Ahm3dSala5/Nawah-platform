using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FinalQ.Domain.Entities;

namespace FinalQ.Infrastructure.Persistence.Configurations;

public class ExamConfiguration : IEntityTypeConfiguration<Exam>
{
    public void Configure(EntityTypeBuilder<Exam> builder)
    {
        builder.Property(x => x.Title).IsRequired().HasMaxLength(150);
        builder.HasIndex(x => x.OwnerId);
    }
}
