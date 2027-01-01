using Microsoft.EntityFrameworkCore;
using Nawah.Domain.Common;

namespace Nawah.Infrastructure.Persistence;

public class NawahContext(DbContextOptions<NawahContext> options) : DbContext(options)
{
    // Every entity has its own IEntityTypeConfiguration under Configurations.
    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NawahContext).Assembly);

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTime.UtcNow;
        return base.SaveChangesAsync(cancellationToken);
    }
}
