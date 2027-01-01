using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nawah.Domain.Entities;

namespace Nawah.Infrastructure.Persistence.Configurations;

public class AiJobConfiguration : IEntityTypeConfiguration<AiJob>
{
    public void Configure(EntityTypeBuilder<AiJob> builder)
    {
        builder.HasIndex(x => new { x.OwnerId, x.Status });
    }
}
