using Microsoft.EntityFrameworkCore;
using FinalQ.Domain.Common;

namespace FinalQ.Infrastructure.Persistence;

public class FinalQContext(DbContextOptions<FinalQContext> options) : DbContext(options)
{
    // Every entity has its own IEntityTypeConfiguration under Configurations.
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FinalQContext).Assembly);

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTime.UtcNow;
        return base.SaveChangesAsync(cancellationToken);
    }
}
