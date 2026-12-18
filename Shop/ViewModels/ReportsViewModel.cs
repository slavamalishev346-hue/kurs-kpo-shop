using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Input;
using Shop.Core;
using Shop.Interfaces.DTO;
using Shop.Interfaces.Services;

namespace Shop.ViewModels
{
    public class ReportsViewModel : BaseViewModel
    {
        private readonly IReportService _reportService;

        public ReportsViewModel(IReportService reportService)
        {
            _reportService = reportService;
            GenerateSalesCommand = new RelayCommand(_ => GenerateSales());
            GenerateCashiersCommand = new RelayCommand(_ => GenerateCashiers());
            GenerateReturnsCommand = new RelayCommand(_ => GenerateReturns());
        }

        public ICommand GenerateSalesCommand { get; }
        public ICommand GenerateCashiersCommand { get; }
        public ICommand GenerateReturnsCommand { get; }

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

            var report = _reportService.GetSalesReport(start, end);

            TotalRevenue = report.TotalRevenue;
            TotalSales = report.TotalSales;
            AverageCheck = report.AverageCheck;
            TotalDiscount = report.TotalDiscount;

            DailySales = new ObservableCollection<DailySalesDto>(
                _reportService.GetDailySales(start, end));
        }

        private void GenerateCashiers()
        {
            if (!TryGetPeriod(out var start, out var end)) return;

            CashierRows = new ObservableCollection<CashierReportDto>(
                _reportService.GetCashierReport(start, end));
        }

        private void GenerateReturns()
        {
            if (!TryGetPeriod(out var start, out var end)) return;

            ReturnRows = new ObservableCollection<ReturnReportDto>(
                _reportService.GetReturnReport(start, end));
        }
    }
}