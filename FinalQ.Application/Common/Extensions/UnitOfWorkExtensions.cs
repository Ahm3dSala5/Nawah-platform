using Microsoft.EntityFrameworkCore;
using FinalQ.Application.Abstractions;
using FinalQ.Domain.Entities;

namespace FinalQ.Application.Common;

public static class UnitOfWorkExtensions
{
    public static IQueryable<T> Owned<T>(this IUnitOfWork uow, Guid userId) where T : OwnedEntity =>
        uow.Repository<T>().Query().Where(x => x.OwnerId == userId);

    public static async Task<T> GetOwnedAsync<T>(this IUnitOfWork uow, Guid userId, Guid id, CancellationToken ct)
        where T : OwnedEntity =>
        await uow.Owned<T>(userId).FirstOrDefaultAsync(x => x.Id == id, ct)
            ?? throw AppException.NotFound(typeof(T).Name);

    public static async Task RemoveWhereAsync<T>(this IUnitOfWork uow, IQueryable<T> query, CancellationToken ct)
        where T : BaseEntity
    {
        var repository = uow.Repository<T>();
        foreach (var entity in await query.ToListAsync(ct)) repository.Remove(entity);
    }

    public static async Task<Guid> CreateAsync<T>(this IUnitOfWork uow, T entity, CancellationToken ct)
        where T : BaseEntity
    {
        await uow.Repository<T>().AddAsync(entity, ct);
        await uow.SaveChangesAsync(ct);
        return entity.Id;
    }
}
