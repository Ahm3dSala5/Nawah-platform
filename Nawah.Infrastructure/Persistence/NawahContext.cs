using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Nawah.Infrastructure.Persistence
{
    public class NawahContext  : DbContext
    {
        public NawahContext(DbContextOptions<NawahContext> options)
            : base(options)
        {

        }


    }
}
