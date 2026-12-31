using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nawah.Infrastructure.Reporsitories
{
    public interface IGenaricRepositort<TypeTable,TypeId>
        where TypeTable : class
        where TypeId : struct
    {
        Task Create(TypeTable table);
        Task<bool> Delete(TypeId Id);
        Task<TypeTable> Get(TypeId Id);
        Task<ICollection<TypeTable>>Get();
    }
}
