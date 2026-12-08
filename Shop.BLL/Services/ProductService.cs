using System;
using System.Collections.Generic;
using System.Linq;
using Shop.Domain.Entities;
using Shop.Interfaces.DTO;
using Shop.Interfaces.Services;
using Shop.Interfaces.UnitOfWork;

namespace Shop.BLL.Services
{
    public class ProductService : IProductService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ProductService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }


        public List<ProductDto> GetAllProducts()
        {
            var products = _unitOfWork.Products.GetList().ToList();
            var allSupplyItems = _unitOfWork.SupplyItems.GetList().ToList();

            return products.Select(p => MapToDto(p, allSupplyItems)).ToList();
        }
       public ProductDto? GetProductById(int id)
{
    var product = _unitOfWork.Products.GetById(id);
    if (product == null) return null;

    var allSupplyItems = _unitOfWork.SupplyItems.GetList().ToList();
    return MapToDto(product, allSupplyItems);
}

        //  Регистрация нового товара
        public void RegisterProduct(ProductDto dto)
        {
            // Проверка на уникальный артикул
            if (_unitOfWork.Products.GetByArticle(dto.Article) != null)
            {
                throw new InvalidOperationException($"Товар с артикулом '{dto.Article}' уже существует.");
            }

            var entity = new Product
            {
                Name = dto.Name,
                Article = dto.Article,
                Price = (double)dto.Price, 
                Cost = (double)dto.Cost
            };

            _unitOfWork.Products.Add(entity);
            _unitOfWork.SaveChanges();
        }

        public void UpdateProduct(ProductDto dto)
        {
            var entity = _unitOfWork.Products.GetById(dto.Id);
            if (entity == null) throw new InvalidOperationException("Товар не найден.");

            var existingByArticle = _unitOfWork.Products.GetByArticle(dto.Article);
            if (existingByArticle != null && existingByArticle.Id != dto.Id)
            {
                throw new InvalidOperationException($"Товар с артикулом '{dto.Article}' уже существует.");
            }

            entity.Name = dto.Name;
            entity.Article = dto.Article;
            entity.Price = (double)dto.Price;
            entity.Cost = (double)dto.Cost;

            _unitOfWork.Products.Update(entity);
            _unitOfWork.SaveChanges();
        }

        public void DeleteProduct(int id)
        {
            var product = _unitOfWork.Products.GetById(id);
            if (product == null) throw new InvalidOperationException("Товар не найден.");

            var allSupplyItems = _unitOfWork.SupplyItems.GetList().ToList();
            int totalQty = allSupplyItems.Where(si => si.ProductId == id).Sum(si => si.QuantityRemain);

            if (totalQty > 0)
                throw new InvalidOperationException("Нельзя удалить товар, у которого есть остатки на складе.");

            _unitOfWork.Products.Delete(id);
            _unitOfWork.SaveChanges();
        }

        public void UpdatePricesByExpiration()
        {
            var supplyItems = _unitOfWork.SupplyItems.GetList();
            bool hasChanges = false;
            DateTime now = DateTime.Now;

            foreach (var item in supplyItems)
            {
                if (!item.ExpiryDate.HasValue || item.QuantityRemain <= 0) continue;

                var supply = _unitOfWork.Supplies.GetById(item.SupplyId);    // дата поставки
                var product = _unitOfWork.Products.GetById(item.ProductId); // розничная цена
                if (supply == null || product == null) continue;
                // для счета
                DateTime expiry = item.ExpiryDate.Value.ToDateTime(TimeOnly.MinValue);
                DateTime supplyDate = supply.Date.ToDateTime(TimeOnly.MinValue);

                double totalDays = (expiry - supplyDate).TotalDays;
                double remainDays = (expiry - now).TotalDays;
                if (totalDays <= 0) continue;

                double fraction = remainDays / totalDays; 

                double? newPrice;
                if (fraction <= 0.25)
                    newPrice = product.Price * 0.7;   
                //else if (fraction <= 0.5)
                //    newPrice = product.Price * 0.8;  
                else
                    newPrice = null;              

                if (newPrice != item.DiscountedPrice)
                {
                    item.DiscountedPrice = newPrice;
                    _unitOfWork.SupplyItems.Update(item);
                    hasChanges = true;
                }
            }

            if (hasChanges) _unitOfWork.SaveChanges();
        }

        public List<ProductDto> GetLowStockProducts()
        {
            return GetAllProducts().Where(p => p.TotalQuantity < 10).ToList();
        }

        public List<ProductDto> GetExpiringSoonProducts()
        {
            return GetAllProducts()
                .Where(p => p.NearestExpiryDate.HasValue && p.NearestExpiryDate.Value <= DateTime.Now.AddDays(20))
                .ToList();
        }

        private ProductDto MapToDto(Product entity, List<Supplyitem> allSupplyItems)
        {
            var dto = new ProductDto
            {
                Id = entity.Id,
                Name = entity.Name,
                Article = entity.Article,
                Price = (decimal)entity.Price,
                Cost = (decimal)entity.Cost
            };

            int totalQty = 0;
            DateTime? nearestExpiry = null;
            var supplyItemsDtos = new List<SupplyItemDto>();

            var productSupplyItems = allSupplyItems.Where(si => si.ProductId == entity.Id).ToList();

            foreach (var item in productSupplyItems)
            {
                totalQty += item.QuantityRemain;

                if (item.QuantityRemain > 0 && item.ExpiryDate.HasValue)
                {
                    DateTime itemExpiry = new DateTime(
                        item.ExpiryDate.Value.Year,
                        item.ExpiryDate.Value.Month,
                        item.ExpiryDate.Value.Day);
                    if (!nearestExpiry.HasValue || itemExpiry < nearestExpiry.Value)
                        nearestExpiry = itemExpiry;
                }

                supplyItemsDtos.Add(new SupplyItemDto
                {
                    Id = item.Id,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    QuantityRemain = item.QuantityRemain,
                    Cost = (decimal)item.Cost,
                    DiscountedPrice = item.DiscountedPrice.HasValue ? (decimal)item.DiscountedPrice : null,
                    ExpiryDate = item.ExpiryDate.HasValue
                        ? new DateTime(item.ExpiryDate.Value.Year, item.ExpiryDate.Value.Month, item.ExpiryDate.Value.Day)
                        : null,
                    ProductName = entity.Name,
                    Article = entity.Article
                });
            }

            dto.TotalQuantity = totalQty;
            dto.NearestExpiryDate = nearestExpiry;
            dto.SupplyItems = supplyItemsDtos;

            return dto;
        }
    }
}