using FinalQ.Domain.Entities;
using FinalQ.Domain.Common;

namespace FinalQ.Application.Abstractions;

public interface IGenericRepository<T> where T : BaseEntity
{
    IQueryable<T> Query();
}
