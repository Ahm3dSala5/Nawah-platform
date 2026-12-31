using Microsoft.EntityFrameworkCore;
using Nawah.Infrastructure.Persistence;
using Nawah.Infrastructure.Reporsitories;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nawah.Application.Implementation
{
    public class GenaricRepository<TypeTable,TypeId> : IGenaricRepositort<TypeTable,TypeId>
        where TypeTable : class
        where TypeId : struct
    {

        private readonly DbSet<TypeTable> _entity;
        public GenaricRepository(NawahContext context)
        {
            _entity = context.Set<TypeTable>();
        }

        public Task Create(TypeTable table)
        {
            throw new NotImplementedException();
        }

        public Task<bool> Delete(TypeId Id)
        {
            throw new NotImplementedException();
        }

        public Task<TypeTable> Get(TypeId Id)
        {
            throw new NotImplementedException();
        }

        public Task<ICollection<TypeTable>> Get()
        {
            throw new NotImplementedException();
        }
    }
}
