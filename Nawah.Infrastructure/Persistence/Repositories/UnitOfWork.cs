using Nawah.Application.Abstractions;
using Nawah.Domain.Common;

namespace Nawah.Infrastructure.Persistence;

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
