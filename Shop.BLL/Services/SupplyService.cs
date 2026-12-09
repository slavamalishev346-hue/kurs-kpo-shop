using System;
using System.Collections.Generic;
using System.Linq;
using Shop.Domain.Entities;
using Shop.Interfaces.DTO;
using Shop.Interfaces.Services;
using Shop.Interfaces.UnitOfWork;

namespace Shop.BLL.Services
{
    public class SupplyService : ISupplyService
    {
        private readonly IUnitOfWork _unitOfWork;

        public SupplyService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public List<SupplyDto> GetAllSupplies()
        {
            var supplies = _unitOfWork.Supplies.GetList().ToList();
            var allItems = _unitOfWork.SupplyItems.GetList().ToList();
            var allProducts = _unitOfWork.Products.GetList().ToList();

            return supplies.Select(s => MapToDto(s, allItems, allProducts)).ToList();
        }

        public SupplyDto CreateSupply(SupplyDto supply, List<SupplyItemDto> items)
        {
            var entity = new Supply
            {
                Date = DateOnly.FromDateTime(supply.Date),
                SupplierName = supply.SupplierName,
                Count = items.Sum(i => i.Quantity)
            };

            _unitOfWork.Supplies.Add(entity);
            _unitOfWork.SaveChanges();

            foreach (var itemDto in items)
            {
                var item = new Supplyitem
                {
                    SupplyId = entity.Id,
                    ProductId = itemDto.ProductId,
                    Quantity = itemDto.Quantity,
                    QuantityRemain = itemDto.Quantity,
                    Cost = (double)itemDto.Cost,
                    ExpiryDate = itemDto.ExpiryDate.HasValue ? DateOnly.FromDateTime(itemDto.ExpiryDate.Value) : null,
                    DiscountedPrice = itemDto.DiscountedPrice.HasValue ? (double?)itemDto.DiscountedPrice : null
                };

                _unitOfWork.SupplyItems.Add(item);
            }

            _unitOfWork.SaveChanges();

            return GetSupplyById(entity.Id);
        }

        public List<SupplyItemDto> GetAvailableStock()
        {
            var items = _unitOfWork.SupplyItems.GetList()
                .Where(i => i.QuantityRemain > 0)
                .ToList();

            var products = _unitOfWork.Products.GetList().ToList();

            return items.Select(i => MapItemToDto(i, products)).ToList();
        }

        public void WriteOff(int supplyItemId, int quantity, string reason, DateTime date)
        {
            if (quantity <= 0)
                throw new InvalidOperationException("Количество к списанию должно быть больше нуля.");

            var item = _unitOfWork.SupplyItems.GetById(supplyItemId);
            if (item == null)
                throw new InvalidOperationException("Партия товара не найдена.");

            if (quantity > item.QuantityRemain)
                throw new InvalidOperationException($"Недостаточно остатка в партии. Доступно: {item.QuantityRemain} шт.");

            item.QuantityRemain -= quantity;
            item.WrittenOff += quantity;
            _unitOfWork.SupplyItems.Update(item);

            _unitOfWork.Writeoffs.Add(new Writeoff
            {
                SupplyItemId = supplyItemId,
                Quantity = quantity,
                Date = date,
                Reason = string.IsNullOrWhiteSpace(reason) ? "Не указана" : reason.Trim()
            });

            _unitOfWork.SaveChanges();
        }

        private SupplyDto GetSupplyById(int id)
        {
            var supply = _unitOfWork.Supplies.GetById(id);
            if (supply == null) return null;

            var allItems = _unitOfWork.SupplyItems.GetList().ToList();
            var allProducts = _unitOfWork.Products.GetList().ToList();

            return MapToDto(supply, allItems, allProducts);
        }

        private SupplyDto MapToDto(Supply entity, List<Supplyitem> allItems, List<Product> allProducts)
        {
            var dto = new SupplyDto
            {
                Id = entity.Id,
                Date = entity.Date.ToDateTime(TimeOnly.MinValue),
                SupplierName = entity.SupplierName,
                Count = entity.Count
            };

            var supplyItems = allItems.Where(i => i.SupplyId == entity.Id).ToList();
            dto.Items = supplyItems.Select(i => MapItemToDto(i, allProducts)).ToList();

            return dto;
        }

        private SupplyItemDto MapItemToDto(Supplyitem entity, List<Product> allProducts)
        {
            var product = allProducts.FirstOrDefault(p => p.Id == entity.ProductId);

            return new SupplyItemDto
            {
                Id = entity.Id,
                ProductId = entity.ProductId,
                ProductName = product?.Name ?? "Неизвестно",
                Article = product?.Article ?? "",
                Quantity = entity.Quantity,
                QuantityRemain = entity.QuantityRemain,
                Cost = (decimal)entity.Cost,
                DiscountedPrice = entity.DiscountedPrice.HasValue ? (decimal?)entity.DiscountedPrice : null,
                ExpiryDate = entity.ExpiryDate.HasValue ? entity.ExpiryDate.Value.ToDateTime(TimeOnly.MinValue) : null,
                WrittenOff = entity.WrittenOff
            };
        }
    }
}