using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows.Input;
using Shop.Core;
using Shop.Interfaces.DTO;
using Shop.Interfaces.Services;
using Shop.Views;

namespace Shop.ViewModels
{
    public class SuppliesViewModel : BaseViewModel
    {
        private readonly ISupplyService _supplyService;
        private List<SupplyDto> _allSupplies;

        public SuppliesViewModel(ISupplyService supplyService)
        {
            _supplyService = supplyService;
            NewSupplyCommand = new RelayCommand(_ => CreateNewSupply());
            WriteOffCommand = new RelayCommand(p => StartWriteOff(p as SupplyItemDto));
            LoadSupplies();
        }

        private ObservableCollection<SupplyDto> _supplies = new ObservableCollection<SupplyDto>();
        public ObservableCollection<SupplyDto> Supplies
        {
            get { return _supplies; }
            set { _supplies = value; OnPropertyChanged(); }
        }

        private SupplyDto _selectedSupply;
        public SupplyDto SelectedSupply
        {
            get { return _selectedSupply; }
            set
            {
                _selectedSupply = value;
                OnPropertyChanged();
            }
        }

        private string _searchText;
        public string SearchText
        {
            get { return _searchText; }
            set
            {
                _searchText = value;
                OnPropertyChanged();
                FilterSupplies();
            }
        }

        public ICommand NewSupplyCommand { get; }
        public ICommand WriteOffCommand { get; }

        private void LoadSupplies()
        {
            try
            {
                _allSupplies = _supplyService.GetAllSupplies()
                    .OrderByDescending(s => s.Date)
                    .ToList();

                FilterSupplies();
            }
            catch (Exception ex)
            {
                _allSupplies = new List<SupplyDto>();
                Supplies = new ObservableCollection<SupplyDto>();
                System.Windows.MessageBox.Show("Не удалось загрузить поставки: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }

        private void FilterSupplies()
        {
            var filtered = string.IsNullOrWhiteSpace(SearchText)
                ? _allSupplies
                : _allSupplies.Where(s => s.SupplierName.Contains(SearchText, StringComparison.OrdinalIgnoreCase)).ToList();

            Supplies = new ObservableCollection<SupplyDto>(filtered);
        }

        private void CreateNewSupply()
        {
            var window = new SupplyEditWindow
            {
                Owner = System.Windows.Application.Current.MainWindow
            };

            if (window.ShowDialog() == true)
            {
                LoadSupplies();
            }
        }

        private void StartWriteOff(SupplyItemDto item)
        {
            if (item == null) return;

            if (item.QuantityRemain <= 0)
            {
                System.Windows.MessageBox.Show("В этой партии нет остатка для списания.", "Списание",
                    System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                return;
            }

            var window = new WriteOffWindow(item)
            {
                Owner = System.Windows.Application.Current.MainWindow
            };

            if (window.ShowDialog() != true) return;

            try
            {
                _supplyService.WriteOff(item.Id, window.Quantity);

                System.Windows.MessageBox.Show(
                    $"Списано {window.Quantity} шт.",
                    "Списание", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);

                var keepId = SelectedSupply?.Id;
                LoadSupplies();
                SelectedSupply = Supplies.FirstOrDefault(s => s.Id == keepId);
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show("Ошибка: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            }
        }
    }
}