using System;
using System.Linq;
using Shop.Interfaces.Services;
using Shop.Interfaces.UnitOfWork;
using Shop.Interfaces.DTO;
using Shop.Domain.Entities;

namespace Shop.BLL.Services
{
    public class LoyaltyService : ILoyaltyService
    {
        private readonly IUnitOfWork _unitOfWork;

        public LoyaltyService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public LoyaltyCardDto GetCardByNumber(string cardNumber)
        {
            var entity = _unitOfWork.LoyaltyCards.GetByCardNumber(cardNumber);

            if (entity == null)
            {
                return null;
            }

            var dto = new LoyaltyCardDto();
            dto.Id = entity.Id;
            dto.CardNumber = entity.CardNumber;
            dto.Points = entity.Points ?? 0;
            dto.Discount = entity.Discount ?? 0;
            dto.Customer = entity.Customer;
            dto.LevelId = entity.LevelId;

            if (entity.Level != null)
            {
                dto.LevelName = entity.Level.Name;
                dto.LevelPercent = (int)entity.Level.Percent;
            }
            else
            {
                dto.LevelName = "Неизвестно";
                dto.LevelPercent = 0;
            }

            return dto;
        }

        public void IssueNewCard(string cardNumber, string customerName)
        {
            var existingCard = _unitOfWork.LoyaltyCards.GetByCardNumber(cardNumber);

            if (existingCard != null)
            {
                throw new Exception("Карта с таким номером уже существует!");
            }

            var newCard = new Loyaltycard();
            newCard.CardNumber = cardNumber;
            newCard.Customer = customerName;
            newCard.Points = 0;
            newCard.Discount = 0;
            newCard.LevelId = 1;

            _unitOfWork.LoyaltyCards.Add(newCard);
            _unitOfWork.SaveChanges();
        }

        //  ПЕРЕСЧЁТ УРОВНЯ ПО СУММЕ ПОКУПОК ЗА ПОСЛЕДНИЕ 30 ДНЕЙ дя аппа
        public void UpdateCardLevel(int cardId)
        {
            var card = _unitOfWork.LoyaltyCards.GetById(cardId);

            if (card == null)
            {
                throw new Exception("Карта не найдена!");
            }

            var periodStart = DateTime.Now.AddDays(-30);

            var sales = _unitOfWork.Sales.GetList()
                .Where(s => s.LoyaltyCardId == cardId && s.Date >= periodStart)
                .ToList();

            decimal totalSpent = sales.Sum(s => (decimal)s.FinalAmount);

            var saleIds = sales.Select(s => s.Id).ToList();
            var saleItems = _unitOfWork.SaleItems.GetList()
                .Where(si => saleIds.Contains(si.SaleId))
                .ToList();
            var saleItemIds = saleItems.Select(si => si.Id).ToList();

            var returns = _unitOfWork.ReturnItems.GetList()
                .Where(r => saleItemIds.Contains(r.SaleItemId))
                .ToList();

            foreach (var ret in returns)
            {
                var saleItem = saleItems.FirstOrDefault(si => si.Id == ret.SaleItemId);
                if (saleItem == null) continue;

                var sale = sales.FirstOrDefault(s => s.Id == saleItem.SaleId);
                if (sale == null) continue;

                decimal paidRatio = sale.TotalAmount > 0
                    ? (decimal)sale.FinalAmount / (decimal)sale.TotalAmount
                    : 1m;

                totalSpent -= (decimal)ret.Amount * paidRatio;
            }

            int newLevelId;

            if (totalSpent >= 30000)
            {
                newLevelId = 3; // Золотой (10%)
            }
            else if (totalSpent >= 10000)
            {
                newLevelId = 2; // Серебряный (5%)
            }
            else
            {
                newLevelId = 1; // Базовый (0%)
            }

            card.LevelId = newLevelId;

            var level = _unitOfWork.LoyaltyLevels.GetById(newLevelId);
            if (level != null)
            {
                card.Discount = (int)level.Percent;
            }

            _unitOfWork.LoyaltyCards.Update(card);
            _unitOfWork.SaveChanges();
        }
    }
}