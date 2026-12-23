using System.Collections.Generic;
using Shop.Interfaces.DTO;

namespace Shop.Interfaces.Services
{
    public interface IReportExporter
    {
        void ExportSalesExcel(string path, SalesReportDto summary, List<DailySalesDto> daily);

        void ExportSalesPdf(string path, SalesReportDto summary, List<DailySalesDto> daily);

        void ExportCashiersExcel(string path, List<CashierReportDto> cashiers);

        void ExportCashiersPdf(string path, List<CashierReportDto> cashiers);

        void ExportReturnsExcel(string path, List<ReturnReportDto> returns);

        void ExportReturnsPdf(string path, List<ReturnReportDto> returns);
    }
}
