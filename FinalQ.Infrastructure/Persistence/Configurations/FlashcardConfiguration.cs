using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FinalQ.Domain.Entities;

namespace FinalQ.Infrastructure.Persistence.Configurations;

public class FlashcardConfiguration : IEntityTypeConfiguration<Flashcard>
{
    public void Configure(EntityTypeBuilder<Flashcard> builder)
    {
        builder.Property(x => x.Front).IsRequired();
        builder.Property(x => x.Back).IsRequired();
        builder.HasIndex(x => new { x.OwnerId, x.DueAt });
    }
}
