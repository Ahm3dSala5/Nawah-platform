using Nawah.Domain.Entities;
using Nawah.Domain.Common;

namespace Nawah.Application.Abstractions;

public interface IUnitOfWork
{
    IGenericRepository<T> Repository<T>() where T : BaseEntity;
    Task<int> SaveChangesAsync(CancellationToken ct = default);
