using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using FinalQ.Domain.Entities;

namespace FinalQ.Infrastructure.Persistence.Configurations;

public class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.Property(x => x.Role).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Content).IsRequired();
        builder.HasIndex(x => new { x.OwnerId, x.LectureId });
    }
}
