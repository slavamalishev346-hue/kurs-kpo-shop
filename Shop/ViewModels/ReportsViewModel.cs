using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using Shop.Core;
using Shop.Interfaces.DTO;
using Shop.Interfaces.Services;

namespace Shop.ViewModels
{
    public class ReportsViewModel : BaseViewModel
    {
        private readonly IReportService _reportService;
        private readonly IReportExporter _exporter;
        private bool _salesReady;
        private bool _cashiersReady;
        private bool _returnsReady;

        public ReportsViewModel(IReportService reportService, IReportExporter exporter)
        {
            _reportService = reportService;
            _exporter = exporter;

            GenerateSalesCommand = new RelayCommand(_ => GenerateSales());
            GenerateCashiersCommand = new RelayCommand(_ => GenerateCashiers());
            GenerateReturnsCommand = new RelayCommand(_ => GenerateReturns());

            ExportSalesExcelCommand = new RelayCommand(_ => ExportSalesExcel());
            ExportSalesPdfCommand = new RelayCommand(_ => ExportSalesPdf());
            ExportCashiersExcelCommand = new RelayCommand(_ => ExportCashiersExcel());
            ExportCashiersPdfCommand = new RelayCommand(_ => ExportCashiersPdf());
            ExportReturnsExcelCommand = new RelayCommand(_ => ExportReturnsExcel());
            ExportReturnsPdfCommand = new RelayCommand(_ => ExportReturnsPdf());
        }

        public ICommand GenerateSalesCommand { get; }
        public ICommand GenerateCashiersCommand { get; }
        public ICommand GenerateReturnsCommand { get; }

        public ICommand ExportSalesExcelCommand { get; }
        public ICommand ExportSalesPdfCommand { get; }
        public ICommand ExportCashiersExcelCommand { get; }
        public ICommand ExportCashiersPdfCommand { get; }
        public ICommand ExportReturnsExcelCommand { get; }
        public ICommand ExportReturnsPdfCommand { get; }

        private DateTime? _startDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        public DateTime? StartDate
        {
            get { return _startDate; }
            set { _startDate = value; OnPropertyChanged(); }
        }

        private DateTime? _endDate = DateTime.Today;
        public DateTime? EndDate
        {
            get { return _endDate; }
            set { _endDate = value; OnPropertyChanged(); }
        }

        private decimal _totalRevenue;
        public decimal TotalRevenue
        {
            get { return _totalRevenue; }
            set { _totalRevenue = value; OnPropertyChanged(); }
        }

        private int _totalSales;
        public int TotalSales
        {
            get { return _totalSales; }
            set { _totalSales = value; OnPropertyChanged(); }
        }

        private decimal _averageCheck;
        public decimal AverageCheck
        {
            get { return _averageCheck; }
            set { _averageCheck = value; OnPropertyChanged(); }
        }

        private decimal _totalDiscount;
        public decimal TotalDiscount
        {
            get { return _totalDiscount; }
            set { _totalDiscount = value; OnPropertyChanged(); }
        }

        private ObservableCollection<DailySalesDto> _dailySales = new ObservableCollection<DailySalesDto>();
        public ObservableCollection<DailySalesDto> DailySales
        {
            get { return _dailySales; }
            set { _dailySales = value; OnPropertyChanged(); }
        }

        private ObservableCollection<CashierReportDto> _cashierRows = new ObservableCollection<CashierReportDto>();
        public ObservableCollection<CashierReportDto> CashierRows
        {
            get { return _cashierRows; }
            set { _cashierRows = value; OnPropertyChanged(); }
        }

        private ObservableCollection<ReturnReportDto> _returnRows = new ObservableCollection<ReturnReportDto>();
        public ObservableCollection<ReturnReportDto> ReturnRows
        {
            get { return _returnRows; }
            set { _returnRows = value; OnPropertyChanged(); }
        }

        private bool TryGetPeriod(out DateTime start, out DateTime end)
        {
            start = default;
            end = default;

            if (StartDate == null || EndDate == null)
            {
                MessageBox.Show("Выберите начало и конец периода.");
                return false;
            }

            if (EndDate.Value.Date < StartDate.Value.Date)
            {
                MessageBox.Show("Дата окончания не может быть раньше даты начала.");
                return false;
            }

            start = StartDate.Value.Date;
            end = EndDate.Value.Date.AddDays(1).AddSeconds(-1);
            return true;
        }

        private void GenerateSales()
        {
            if (!TryGetPeriod(out var start, out var end)) return;

            try
            {
                var report = _reportService.GetSalesReport(start, end);

                TotalRevenue = report.TotalRevenue;
                TotalSales = report.TotalSales;
                AverageCheck = report.AverageCheck;
                TotalDiscount = report.TotalDiscount;

                DailySales = new ObservableCollection<DailySalesDto>(
                    _reportService.GetDailySales(start, end));

                _salesReady = true;
            }
            catch (Exception ex)
            {
                _salesReady = false;
                MessageBox.Show("Не удалось сформировать отчёт: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateCashiers()
        {
            if (!TryGetPeriod(out var start, out var end)) return;

            try
            {
                CashierRows = new ObservableCollection<CashierReportDto>(
                    _reportService.GetCashierReport(start, end));

                _cashiersReady = true;
            }
            catch (Exception ex)
            {
                _cashiersReady = false;
                MessageBox.Show("Не удалось сформировать отчёт: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateReturns()
        {
            if (!TryGetPeriod(out var start, out var end)) return;

            try
            {
                ReturnRows = new ObservableCollection<ReturnReportDto>(
                    _reportService.GetReturnReport(start, end));

                _returnsReady = true;
            }
            catch (Exception ex)
            {
                _returnsReady = false;
                MessageBox.Show("Не удалось сформировать отчёт: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportSalesExcel()
        {
            if (!_salesReady)
            {
                MessageBox.Show("Сначала сформируйте отчёт по продажам.");
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "Excel (*.xlsx)|*.xlsx",
                FileName = "Отчёт по продажам.xlsx"
            };

            if (dialog.ShowDialog() != true) return;

            var summary = new SalesReportDto
            {
                StartDate = StartDate.Value,
                EndDate = EndDate.Value,
                TotalRevenue = TotalRevenue,
                TotalSales = TotalSales,
                AverageCheck = AverageCheck,
                TotalDiscount = TotalDiscount
            };

            try
            {
                _exporter.ExportSalesExcel(dialog.FileName, summary, DailySales.ToList());
                MessageBox.Show("Файл сохранён: " + dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка экспорта: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportSalesPdf()
        {
            if (!_salesReady)
            {
                MessageBox.Show("Сначала сформируйте отчёт по продажам.");
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = "Отчёт по продажам.pdf"
            };

            if (dialog.ShowDialog() != true) return;

            var summary = new SalesReportDto
            {
                StartDate = StartDate.Value,
                EndDate = EndDate.Value,
                TotalRevenue = TotalRevenue,
                TotalSales = TotalSales,
                AverageCheck = AverageCheck,
                TotalDiscount = TotalDiscount
            };

            try
            {
                _exporter.ExportSalesPdf(dialog.FileName, summary, DailySales.ToList());
                MessageBox.Show("Файл сохранён: " + dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка экспорта: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportCashiersExcel()
        {
            if (!_cashiersReady)
            {
                MessageBox.Show("Сначала сформируйте отчёт по кассирам.");
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "Excel (*.xlsx)|*.xlsx",
                FileName = "Отчёт по кассирам.xlsx"
            };

            if (dialog.ShowDialog() != true) return;

            try
            {
                _exporter.ExportCashiersExcel(dialog.FileName, CashierRows.ToList());
                MessageBox.Show("Файл сохранён: " + dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка экспорта: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportCashiersPdf()
        {
            if (!_cashiersReady)
            {
                MessageBox.Show("Сначала сформируйте отчёт по кассирам.");
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = "Отчёт по кассирам.pdf"
            };

            if (dialog.ShowDialog() != true) return;

            try
            {
                _exporter.ExportCashiersPdf(dialog.FileName, CashierRows.ToList());
                MessageBox.Show("Файл сохранён: " + dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка экспорта: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportReturnsExcel()
        {
            if (!_returnsReady)
            {
                MessageBox.Show("Сначала сформируйте отчёт по возвратам.");
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "Excel (*.xlsx)|*.xlsx",
                FileName = "Отчёт по возвратам.xlsx"
            };

            if (dialog.ShowDialog() != true) return;

            try
            {
                _exporter.ExportReturnsExcel(dialog.FileName, ReturnRows.ToList());
                MessageBox.Show("Файл сохранён: " + dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка экспорта: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ExportReturnsPdf()
        {
            if (!_returnsReady)
            {
                MessageBox.Show("Сначала сформируйте отчёт по возвратам.");
                return;
            }

            var dialog = new SaveFileDialog
            {
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = "Отчёт по возвратам.pdf"
            };

            if (dialog.ShowDialog() != true) return;

            try
            {
                _exporter.ExportReturnsPdf(dialog.FileName, ReturnRows.ToList());
                MessageBox.Show("Файл сохранён: " + dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка экспорта: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
