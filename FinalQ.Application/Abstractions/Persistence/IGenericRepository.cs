using FinalQ.Domain.Entities;
using FinalQ.Domain.Common;

namespace FinalQ.Application.Abstractions;

public interface IGenericRepository<T> where T : BaseEntity
{
    IQueryable<T> Query();
    Task<T?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(T entity, CancellationToken ct = default);
    void Remove(T entity);
}
