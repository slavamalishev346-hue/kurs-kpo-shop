using System;
using System.Collections.Generic;
using System.Linq;
using Shop.Interfaces.DTO;
using Shop.Interfaces.Services;
using Shop.Interfaces.UnitOfWork;

namespace Shop.BLL.Services
{
    public class ReportService : IReportService
    {
        private readonly IUnitOfWork _unitOfWork;

        public ReportService(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public SalesReportDto GetSalesReport(DateTime startDate, DateTime endDate)
        {
            var sales = _unitOfWork.Sales.GetList()
                .Where(s => s.Date >= startDate && s.Date <= endDate)
                .ToList();

            var totalRevenue = sales.Sum(s => s.FinalAmount);
            var totalSales = sales.Count;
            var averageCheck = totalSales > 0 ? totalRevenue / totalSales : 0;
            var totalDiscount = sales.Sum(s => s.DiscountAmount);

            return new SalesReportDto
            {
                StartDate = startDate,
                EndDate = endDate,
                TotalRevenue = (decimal)totalRevenue,
                TotalSales = totalSales,
                AverageCheck = (decimal)averageCheck,
                TotalDiscount = (decimal)totalDiscount
            };
        }

        public List<CashierReportDto> GetCashierReport(DateTime startDate, DateTime endDate)
        {
            var sales = _unitOfWork.Sales.GetList()
                .Where(s => s.Date >= startDate && s.Date <= endDate)
                .ToList();

            var returns = _unitOfWork.ReturnItems.GetList()
                .Where(r => r.Date >= startDate && r.Date <= endDate)
                .ToList();

            var users = _unitOfWork.Users.GetList().ToList();

            return sales
                .GroupBy(s => s.CashierId)
                .Select(g =>
                {
                    var cashierReturns = returns.Where(r => r.CashierId == g.Key).ToList();
                    var cashier = users.FirstOrDefault(u => u.Id == g.Key);
                    var totalAmount = g.Sum(s => s.FinalAmount);
                    var salesCount = g.Count();
                    var returnsCount = cashierReturns.Count;
                    var daysWithSales = g.Select(s => s.Date.Date).Distinct().Count();
                    var averagePerDay = daysWithSales > 0 ? (decimal)totalAmount / daysWithSales : 0m;
                    var totalReturns = cashierReturns.Sum(r => (decimal)r.Amount);
                    return new CashierReportDto
                    {
                        CashierName = cashier?.FullName ?? "Неизвестно",
                        ReportDate = endDate,
                        TotalAmount = (decimal)totalAmount,
                        SalesCount = salesCount,
                        ReturnsCount = returnsCount,
                        AveragePerDay = averagePerDay,
                        TotalReturns = totalReturns,
                    };
                })
                .ToList();
        }

        public List<DailySalesDto> GetDailySales(DateTime startDate, DateTime endDate)
        {
            var sales = _unitOfWork.Sales.GetList()
        .Where(s => s.Date >= startDate && s.Date <= endDate)
        .ToList();

            return sales
                .GroupBy(s => s.Date.Date)
                .OrderBy(g => g.Key)
                .Select(g => new DailySalesDto
                {
                    Date = g.Key,
                    CheckCount = g.Count(),
                    TotalAmount = (decimal)g.Sum(s => s.FinalAmount),
                    AverageCheck = (decimal)g.Average(s => s.FinalAmount)
                })
                .ToList();
        }

        public List<ReturnReportDto> GetReturnReport(DateTime startDate, DateTime endDate)
        {
            var returns = _unitOfWork.ReturnItems.GetList()
        .Where(r => r.Date >= startDate && r.Date <= endDate)
        .OrderBy(r => r.Date)
        .ToList();

            var saleItems = _unitOfWork.SaleItems.GetList().ToDictionary(x => x.Id);
            var supplyItems = _unitOfWork.SupplyItems.GetList().ToDictionary(x => x.Id);
            var products = _unitOfWork.Products.GetList().ToDictionary(x => x.Id);
            var users = _unitOfWork.Users.GetList().ToDictionary(x => x.Id);

            return returns.Select(r =>
            {
                string productName = "—";

                if (saleItems.TryGetValue(r.SaleItemId, out var saleItem) &&
                    supplyItems.TryGetValue(saleItem.SupplyItemId, out var supplyItem) &&
                    products.TryGetValue(supplyItem.ProductId, out var product))
                {
                    productName = product.Name;
                }

                users.TryGetValue(r.CashierId, out var cashier);

                return new ReturnReportDto
                {
                    Date = r.Date,
                    ProductName = productName,
                    Quantity = r.Quantity,
                    Amount = (decimal)r.Amount,
                    CashierName = cashier?.FullName ?? "Неизвестно"
                };
            }).ToList();
        }
    }
}