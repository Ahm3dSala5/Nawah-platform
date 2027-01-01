using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nawah.Domain.Entities;

namespace Nawah.Infrastructure.Persistence.Configurations;

public class StudyGroupConfiguration : IEntityTypeConfiguration<StudyGroup>
{
    public void Configure(EntityTypeBuilder<StudyGroup> builder)
    {
        builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
        builder.Property(x => x.InviteCode).IsRequired().HasMaxLength(12);
        builder.HasIndex(x => x.InviteCode).IsUnique();
    }
}
