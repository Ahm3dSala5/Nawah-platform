using Nawah.Domain.Entities;
using Nawah.Domain.Common;

namespace Nawah.Application.Abstractions;

public interface IGenericRepository<T> where T : BaseEntity
{
    IQueryable<T> Query();
