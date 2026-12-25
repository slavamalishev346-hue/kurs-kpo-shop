using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using Shop.Core;
using Shop.Interfaces.DTO;
using Shop.Interfaces.Services;

namespace Shop.ViewModels
{
    public class SupplyEditViewModel : BaseViewModel
    {
        private readonly ISupplyService _supplyService;

        public SupplyEditViewModel(ISupplyService supplyService, IProductService productService)
        {
            _supplyService = supplyService;

            try
            {
                Products = productService.GetAllProducts();
            }
            catch (Exception ex)
            {
                Products = new List<ProductDto>();
                MessageBox.Show("Не удалось загрузить товары: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            SupplyDate = DateTime.Today;
            Items = new ObservableCollection<SupplyItemEditModel>();

            AddRowCommand = new RelayCommand(_ => AddRow());
            RemoveRowCommand = new RelayCommand(p => RemoveRow(p as SupplyItemEditModel));
            SaveCommand = new RelayCommand(_ => Save());
            CancelCommand = new RelayCommand(_ => RequestClose(false));

            AddRow();
        }

        public List<ProductDto> Products { get; }

        private DateTime _supplyDate;
        public DateTime SupplyDate
        {
            get { return _supplyDate; }
            set { _supplyDate = value; OnPropertyChanged(); }
        }

        private string _supplierName;
        public string SupplierName
        {
            get { return _supplierName; }
            set { _supplierName = value; OnPropertyChanged(); }
        }

        public ObservableCollection<SupplyItemEditModel> Items { get; }

        public ICommand AddRowCommand { get; }
        public ICommand RemoveRowCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

        public event Action<bool> CloseRequested;

        private void AddRow()
        {
            var item = new SupplyItemEditModel { Quantity = 1, Cost = 0 };
            item.PropertyChanged += Item_PropertyChanged;
            Items.Add(item);
        }

        private void RemoveRow(SupplyItemEditModel item)
        {
            if (item == null) return;
            item.PropertyChanged -= Item_PropertyChanged;
            Items.Remove(item);
        }

        private void Item_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(SupplyItemEditModel.ProductId)) return;

            var item = (SupplyItemEditModel)sender;
            var product = Products.FirstOrDefault(p => p.Id == item.ProductId);
            item.ProductName = product?.Name ?? "";
            item.Article = product?.Article ?? "";
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(SupplierName))
            {
                MessageBox.Show("Укажите поставщика.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (Items.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы одну партию.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var invalid = Items.FirstOrDefault(i => i.ProductId <= 0 || i.Quantity <= 0 || i.Cost <= 0);
            if (invalid != null)
            {
                MessageBox.Show("В каждой партии укажите товар, количество (>0) и себестоимость (>0).",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Маппим EditModel  DTO
                var supply = new SupplyDto
                {
                    Date = SupplyDate,
                    SupplierName = SupplierName.Trim()
                };

                var itemsDto = Items.Select(i => new SupplyItemDto
                {
                    ProductId = i.ProductId,
                    Quantity = i.Quantity,
                    Cost = i.Cost,
                    ExpiryDate = i.ExpiryDate
                }).ToList();

                _supplyService.CreateSupply(supply, itemsDto);

                MessageBox.Show("Поставка создана.", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                RequestClose(true);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RequestClose(bool result)
        {
            CloseRequested?.Invoke(result);
        }
    }
}