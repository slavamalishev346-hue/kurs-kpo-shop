using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Shop.Domain.Entities;
using Shop.Interfaces.Repositories;

namespace Shop.DAL.Repositories
{
    public class ProductRepository : Repository<Product>, IProductRepository
    {
        public ProductRepository(MagazContext context) : base(context) { }

        public Product? GetByArticle(string article)
        {
            return _context.Products
                .AsNoTracking()
                .FirstOrDefault(p => p.Article == article);
        }

        public IEnumerable<Supplyitem> GetSupplyItemsByProductId(int productId)
        {
            return _context.Supplyitems
                .Where(si => si.ProductId == productId)
                .AsNoTracking()
                .ToList();
        }
    }
}
