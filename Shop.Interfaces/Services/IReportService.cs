using Shop.Interfaces.DTO;
using System;

namespace Shop.Interfaces.Services
{
    public interface IReportService
    {
        SalesReportDto GetSalesReport(DateTime startDate, DateTime endDate);

        // Таблица "Продажи по дням"
        List<DailySalesDto> GetDailySales(DateTime startDate, DateTime endDate);

        // Таблица "Отчёт по кассирам" (все кассиры за период)
        List<CashierReportDto> GetCashierReport(DateTime startDate, DateTime endDate);

        // Таблица "Отчёт по возвратам"
        List<ReturnReportDto> GetReturnReport(DateTime startDate, DateTime endDate);
    }
}