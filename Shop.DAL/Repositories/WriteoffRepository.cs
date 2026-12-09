using Shop.Domain.Entities;
using Shop.Interfaces.Repositories;

namespace Shop.DAL.Repositories
{
    public class WriteoffRepository : Repository<Writeoff>, IWriteoffRepository
    {
        public WriteoffRepository(MagazContext context) : base(context) { }
    }
}
