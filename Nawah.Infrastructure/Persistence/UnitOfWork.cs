using Microsoft.EntityFrameworkCore;
using Nawah.Application.Abstractions;
using Nawah.Domain.Entities;

namespace Nawah.Infrastructure.Persistence;

public class GenericRepository<T>(NawahContext context) : IGenericRepository<T> where T : BaseEntity
{
    private readonly DbSet<T> _set = context.Set<T>();

    public IQueryable<T> Query() => _set;
    public async Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _set.FindAsync([id], ct);
    public async Task AddAsync(T entity, CancellationToken ct = default) => await _set.AddAsync(entity, ct);
    public void Remove(T entity) => _set.Remove(entity);
}

public class UnitOfWork(NawahContext context) : IUnitOfWork
{
    private readonly Dictionary<Type, object> _repositories = new();

    public IGenericRepository<T> Repository<T>() where T : BaseEntity
    {
        if (!_repositories.TryGetValue(typeof(T), out var repository))
            _repositories[typeof(T)] = repository = new GenericRepository<T>(context);
        return (IGenericRepository<T>)repository;
    }

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => context.SaveChangesAsync(ct);
}
