using System.Collections.Generic;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Shop.Interfaces.DTO;
using Shop.Interfaces.Services;

namespace Shop.DAL.Export
{
    public class ReportExporter : IReportExporter
    {
        public void ExportSalesExcel(string path, SalesReportDto summary, List<DailySalesDto> daily)
        {
            using var wb = new XLWorkbook();
            var ws = wb.AddWorksheet("Продажи");

            ws.Cell(1, 1).Value = "Отчёт по продажам";
            ws.Cell(2, 1).Value = "Период";
            ws.Cell(2, 2).Value = summary.StartDate.ToString("dd.MM.yyyy") + " — " + summary.EndDate.ToString("dd.MM.yyyy");
            ws.Cell(3, 1).Value = "Выручка";
            ws.Cell(3, 2).Value = (double)summary.TotalRevenue;
            ws.Cell(4, 1).Value = "Чеков";
            ws.Cell(4, 2).Value = summary.TotalSales;
            ws.Cell(5, 1).Value = "Средний чек";
            ws.Cell(5, 2).Value = (double)summary.AverageCheck;
            ws.Cell(6, 1).Value = "Скидки";
            ws.Cell(6, 2).Value = (double)summary.TotalDiscount;

            ws.Cell(8, 1).Value = "Дата";
            ws.Cell(8, 2).Value = "Чеков";
            ws.Cell(8, 3).Value = "Сумма";
            ws.Cell(8, 4).Value = "Средний чек";

            for (int i = 0; i < daily.Count; i++)
            {
                int row = 9 + i;
                ws.Cell(row, 1).Value = daily[i].Date.ToString("dd.MM.yyyy");
                ws.Cell(row, 2).Value = daily[i].CheckCount;
                ws.Cell(row, 3).Value = (double)daily[i].TotalAmount;
                ws.Cell(row, 4).Value = (double)daily[i].AverageCheck;
            }

            ws.Columns().AdjustToContents();
            wb.SaveAs(path);
        }

        public void ExportSalesPdf(string path, SalesReportDto summary, List<DailySalesDto> daily)
        {
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Content().Column(col =>
                    {
                        col.Item().Text("Отчёт по продажам").Bold().FontSize(16);
                        col.Item().Text("Период: " + summary.StartDate.ToString("dd.MM.yyyy") + " — " + summary.EndDate.ToString("dd.MM.yyyy"));

                        col.Item().PaddingTop(10).Text("Выручка: " + summary.TotalRevenue.ToString("0.00"));
                        col.Item().Text("Чеков: " + summary.TotalSales);
                        col.Item().Text("Средний чек: " + summary.AverageCheck.ToString("0.00"));
                        col.Item().Text("Скидки: " + summary.TotalDiscount.ToString("0.00"));

                        col.Item().PaddingTop(15).Text("Продажи по дням").Bold();
                        col.Item().PaddingTop(5).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);
                                columns.RelativeColumn();
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Text("Дата").Bold();
                                header.Cell().Text("Чеков").Bold();
                                header.Cell().Text("Сумма").Bold();
                                header.Cell().Text("Средний чек").Bold();
                            });

                            foreach (var d in daily)
                            {
                                table.Cell().Text(d.Date.ToString("dd.MM.yyyy"));
                                table.Cell().Text(d.CheckCount.ToString());
                                table.Cell().Text(d.TotalAmount.ToString("0.00"));
                                table.Cell().Text(d.AverageCheck.ToString("0.00"));
                            }
                        });
                    });
                });
            }).GeneratePdf(path);
        }

        public void ExportCashiersExcel(string path, List<CashierReportDto> cashiers)
        {
            using var wb = new XLWorkbook();
            var ws = wb.AddWorksheet("Кассиры");

            ws.Cell(1, 1).Value = "Кассир";
            ws.Cell(1, 2).Value = "Чеков";
            ws.Cell(1, 3).Value = "Сумма продаж";
            ws.Cell(1, 4).Value = "Среднее за день";
            ws.Cell(1, 5).Value = "Возвратов";
            ws.Cell(1, 6).Value = "Сумма возвратов";

            for (int i = 0; i < cashiers.Count; i++)
            {
                int row = 2 + i;
                var c = cashiers[i];
                ws.Cell(row, 1).Value = c.CashierName;
                ws.Cell(row, 2).Value = c.SalesCount;
                ws.Cell(row, 3).Value = (double)c.TotalAmount;
                ws.Cell(row, 4).Value = (double)c.AveragePerDay;
                ws.Cell(row, 5).Value = c.ReturnsCount;
                ws.Cell(row, 6).Value = (double)c.TotalReturns;
            }

            ws.Columns().AdjustToContents();
            wb.SaveAs(path);
        }

        public void ExportCashiersPdf(string path, List<CashierReportDto> cashiers)
        {
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Content().Column(col =>
                    {
                        col.Item().Text("Отчёт по кассирам").Bold().FontSize(16);

                        col.Item().PaddingTop(10).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(3);
                                columns.RelativeColumn();
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn();
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Text("Кассир").Bold();
                                header.Cell().Text("Чеков").Bold();
                                header.Cell().Text("Сумма продаж").Bold();
                                header.Cell().Text("Среднее за день").Bold();
                                header.Cell().Text("Возвратов").Bold();
                                header.Cell().Text("Сумма возвратов").Bold();
                            });

                            foreach (var c in cashiers)
                            {
                                table.Cell().Text(c.CashierName);
                                table.Cell().Text(c.SalesCount.ToString());
                                table.Cell().Text(c.TotalAmount.ToString("0.00"));
                                table.Cell().Text(c.AveragePerDay.ToString("0.00"));
                                table.Cell().Text(c.ReturnsCount.ToString());
                                table.Cell().Text(c.TotalReturns.ToString("0.00"));
                            }
                        });
                    });
                });
            }).GeneratePdf(path);
        }

        public void ExportReturnsExcel(string path, List<ReturnReportDto> returns)
        {
            using var wb = new XLWorkbook();
            var ws = wb.AddWorksheet("Возвраты");

            ws.Cell(1, 1).Value = "Дата";
            ws.Cell(1, 2).Value = "Товар";
            ws.Cell(1, 3).Value = "Кол-во";
            ws.Cell(1, 4).Value = "Сумма";
            ws.Cell(1, 5).Value = "Кассир";

            for (int i = 0; i < returns.Count; i++)
            {
                int row = 2 + i;
                var r = returns[i];
                ws.Cell(row, 1).Value = r.Date.ToString("dd.MM.yyyy HH:mm");
                ws.Cell(row, 2).Value = r.ProductName;
                ws.Cell(row, 3).Value = r.Quantity;
                ws.Cell(row, 4).Value = (double)r.Amount;
                ws.Cell(row, 5).Value = r.CashierName;
            }

            ws.Columns().AdjustToContents();
            wb.SaveAs(path);
        }

        public void ExportReturnsPdf(string path, List<ReturnReportDto> returns)
        {
            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(10));

                    page.Content().Column(col =>
                    {
                        col.Item().Text("Отчёт по возвратам").Bold().FontSize(16);

                        col.Item().PaddingTop(10).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(3);
                                columns.RelativeColumn();
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Text("Дата").Bold();
                                header.Cell().Text("Товар").Bold();
                                header.Cell().Text("Кол-во").Bold();
                                header.Cell().Text("Сумма").Bold();
                                header.Cell().Text("Кассир").Bold();
                            });

                            foreach (var r in returns)
                            {
                                table.Cell().Text(r.Date.ToString("dd.MM.yyyy HH:mm"));
                                table.Cell().Text(r.ProductName);
                                table.Cell().Text(r.Quantity.ToString());
                                table.Cell().Text(r.Amount.ToString("0.00"));
                                table.Cell().Text(r.CashierName);
                            }
                        });
                    });
                });
            }).GeneratePdf(path);
        }
    }
}
