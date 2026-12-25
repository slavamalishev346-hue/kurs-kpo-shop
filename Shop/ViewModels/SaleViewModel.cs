using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using Shop.Core;
using Shop.Interfaces.DTO;
using Shop.Interfaces.Services;

namespace Shop.ViewModels
{
    public class SaleViewModel : BaseViewModel
    {
        private readonly ISaleService _saleService;
        private readonly IProductService _productService;
        private readonly int _currentCashierId; 

        //  Списки 
        private ObservableCollection<ProductDto> _availableProducts;
        public ObservableCollection<ProductDto> AvailableProducts
        {
            get { return _availableProducts; }
            set
            {
                _availableProducts = value;
                OnPropertyChanged(nameof(AvailableProducts));
            }
        }

        private ProductDto _selectedProduct;
        public ProductDto SelectedProduct
        {
            get { return _selectedProduct; }
            set
            {
                _selectedProduct = value;
                OnPropertyChanged(nameof(SelectedProduct));
                UpdateBatches();
            }
        }
        private ObservableCollection<SupplyItemDto> _availableBatches = new ObservableCollection<SupplyItemDto>();
        public ObservableCollection<SupplyItemDto> AvailableBatches
        {
            get => _availableBatches;
            set
            {
                _availableBatches = value;
                OnPropertyChanged(nameof(AvailableBatches));
            }
        }

        private SupplyItemDto _selectedBatch;
        public SupplyItemDto SelectedBatch
        {
            get => _selectedBatch;
            set
            {
                _selectedBatch = value;
                OnPropertyChanged(nameof(SelectedBatch));
                UpdateSelectedBatchPrice();
            }
        }
        private List<ProductDto> _allProducts;
        private decimal? _selectedBatchPrice;
        public decimal? SelectedBatchPrice
        {
            get => _selectedBatchPrice;
            set
            {
                _selectedBatchPrice = value;
                OnPropertyChanged(nameof(SelectedBatchPrice));
            }
        }

        private void UpdateSelectedBatchPrice()
        {
            if (SelectedBatch != null && SelectedProduct != null)
            {
                decimal price = SelectedBatch.DiscountedPrice ?? SelectedProduct.Price;
                SelectedBatchPrice = price;
                SelectedBatchHasDiscount = price < SelectedProduct.Price;
            }
            else
            {
                SelectedBatchPrice = null;
                SelectedBatchHasDiscount = false;
            }
        }
        private bool _selectedBatchHasDiscount;
        public bool SelectedBatchHasDiscount
        {
            get => _selectedBatchHasDiscount;
            set
            {
                _selectedBatchHasDiscount = value;
                OnPropertyChanged(nameof(SelectedBatchHasDiscount));
            }
        }

       
        private string _searchText;
        public string SearchText
        {
            get { return _searchText; }
            set
            {
                _searchText = value;
                OnPropertyChanged(nameof(SearchText));
                FilterProducts(); 
            }
        }

        private ObservableCollection<SaleItemDto> _cart;
        public ObservableCollection<SaleItemDto> Cart
        {
            get { return _cart; }
            set
            {
                _cart = value;
                OnPropertyChanged(nameof(Cart));
                RecalculateTotals();
            }
        }

        
        private int _quantityToAdd = 1;
        public int QuantityToAdd
        {
            get { return _quantityToAdd; }
            set
            {
                _quantityToAdd = value;
                OnPropertyChanged(nameof(QuantityToAdd));
            }
        }

     
        private string _loyaltyCardNumber;
        public string LoyaltyCardNumber
        {
            get { return _loyaltyCardNumber; }
            set
            {
                _loyaltyCardNumber = value;
                OnPropertyChanged(nameof(LoyaltyCardNumber));
            }
        }

        private decimal _cardDiscountPercent;
        public decimal CardDiscountPercent
        {
            get { return _cardDiscountPercent; }
            set
            {
                _cardDiscountPercent = value;
                OnPropertyChanged(nameof(CardDiscountPercent));
            }
        }

        private string _cardCustomerName;
        public string CardCustomerName
        {
            get { return _cardCustomerName; }
            set
            {
                _cardCustomerName = value;
                OnPropertyChanged(nameof(CardCustomerName));
            }
        }

        // Итоги 
        private decimal _totalAmount;
        public decimal TotalAmount
        {
            get { return _totalAmount; }
            set
            {
                _totalAmount = value;
                OnPropertyChanged(nameof(TotalAmount));
            }
        }

        private decimal _discountAmount;
        public decimal DiscountAmount
        {
            get { return _discountAmount; }
            set
            {
                _discountAmount = value;
                OnPropertyChanged(nameof(DiscountAmount));
            }
        }

        private decimal _finalAmount;
        public decimal FinalAmount
        {
            get { return _finalAmount; }
            set
            {
                _finalAmount = value;
                OnPropertyChanged(nameof(FinalAmount));
            }
        }

      
        public RelayCommand AddToCartCommand { get; }
        public RelayCommand RemoveFromCartCommand { get; }
        public RelayCommand CheckoutCommand { get; }
        public RelayCommand ClearCartCommand { get; }
        public RelayCommand ApplyCardCommand { get; }   
        public RelayCommand ResetCardCommand { get; }   

        public SaleViewModel(ISaleService saleService, IProductService productService, int cashierId)
        {
            _saleService = saleService;
            _productService = productService;
            _currentCashierId = cashierId; 
            Cart = new ObservableCollection<SaleItemDto>();

            Cart.CollectionChanged += Cart_CollectionChanged;
            AddToCartCommand = new RelayCommand(param => AddToCart(SelectedProduct));
            RemoveFromCartCommand = new RelayCommand(param => RemoveFromCart(param as SaleItemDto));
            CheckoutCommand = new RelayCommand(_ => ProcessCheckout());
            ClearCartCommand = new RelayCommand(_ => { Cart.Clear(); RecalculateTotals(); });
            ApplyCardCommand = new RelayCommand(_ => ApplyLoyaltyCard());
            ResetCardCommand = new RelayCommand(_ => ResetLoyaltyCard());

            LoadAvailableProducts();
        }

        private void LoadAvailableProducts()
        {
            try
            {
                _allProducts = _productService.GetAllProducts()
                    .Where(p => p.TotalQuantity > 0)
                    .ToList();

                FilterProducts();
            }
            catch (Exception ex)
            {
                _allProducts = new List<ProductDto>();
                FilterProducts();
                MessageBox.Show("Не удалось загрузить товары: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddToCart(ProductDto product)
        {
            if (product == null)
            {
                MessageBox.Show("Выберите товар из списка!", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (QuantityToAdd <= 0)
            {
                MessageBox.Show("Количество должно быть больше нуля!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var supplyItem = SelectedBatch;
            if (supplyItem == null)
            {
                MessageBox.Show("Товара нет в наличии!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if(supplyItem.ExpiryDate.HasValue && supplyItem.ExpiryDate.Value.Date < DateTime.Today)
{
                MessageBox.Show(
                    $"Партия №{supplyItem.Id} просрочена (годен до {supplyItem.ExpiryDate:dd.MM.yyyy}).\nТовар не может быть продан!",
                    "Просроченный товар", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var existingItem = Cart.FirstOrDefault(ci => ci.SupplyItemId == supplyItem.Id);
            int currentQty = existingItem != null ? existingItem.Quantity : 0;

            if (currentQty + QuantityToAdd > supplyItem.QuantityRemain)
            {
                MessageBox.Show(
                    $"Недостаточно остатка! Доступно: {supplyItem.QuantityRemain - currentQty} шт.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            decimal priceAtSale = supplyItem.DiscountedPrice.HasValue
                       ? supplyItem.DiscountedPrice.Value
                       : product.Price;

            if (existingItem != null)
            {
                Cart.Remove(existingItem);
                Cart.Add(new SaleItemDto
                {
                    SupplyItemId = supplyItem.Id,
                    ProductName = existingItem.ProductName,
                    Article = existingItem.Article,
                    Quantity = existingItem.Quantity + QuantityToAdd,
                    PriceAtSale = existingItem.PriceAtSale,
                    IsDiscounted = supplyItem.DiscountedPrice.HasValue,
                });
            }
            else
            {
                Cart.Add(new SaleItemDto
                {
                    SupplyItemId = supplyItem.Id,
                    ProductName = product.Name,
                    Article = product.Article,
                    Quantity = QuantityToAdd,
                    PriceAtSale = priceAtSale,
                    IsDiscounted = supplyItem.DiscountedPrice.HasValue,
                });
            }

            QuantityToAdd = 1; 
            RecalculateTotals();
        }

        private void RemoveFromCart(SaleItemDto item)
        {
            if (item == null) return;
            Cart.Remove(item);
            RecalculateTotals();
        }


        private void RecalculateTotals()
        {
            var (total, discount, final) = _saleService.CalculateTotals(Cart.ToList(), CardDiscountPercent);
            TotalAmount = total;
            DiscountAmount = discount;
            FinalAmount = final;
        }
        private void ApplyLoyaltyCard()
        {
            if (string.IsNullOrWhiteSpace(LoyaltyCardNumber))
            {
                MessageBox.Show("Введите номер карты!", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                CardDiscountPercent = _saleService.GetLoyaltyDiscountPercent(LoyaltyCardNumber);
                CardCustomerName = $"Скидка {CardDiscountPercent:0}% применена";
                RecalculateTotals();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                CardDiscountPercent = 0;
                CardCustomerName = "";
                RecalculateTotals();
            }
        }

        private void ResetLoyaltyCard()
        {
            LoyaltyCardNumber = "";
            CardDiscountPercent = 0;
            CardCustomerName = "";
            RecalculateTotals();
        }

        private void ProcessCheckout()
        {
            if (!Cart.Any())
            {
                MessageBox.Show("Чек пуст!", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                var saleDto = _saleService.CreateSale(
                    Cart.ToList(), LoyaltyCardNumber, _currentCashierId);

                MessageBox.Show(
                    $"Продажа №{saleDto.Id} оформлена!\n" +
                    $"Сумма: {saleDto.TotalAmount:0.00} ₽\n" +
                    $"Скидка: {saleDto.DiscountAmount:0.00} ₽\n" +
                    $"К оплате: {saleDto.FinalAmount:0.00} ₽",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                Cart.Clear();
                ResetLoyaltyCard();
                SearchText = "";
                SelectedBatch = null;
                SelectedProduct = null;
                LoadAvailableProducts();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
     "Ошибка: " + (ex.InnerException?.Message ?? ex.Message) +
     $"\n[кассир в VM = {_currentCashierId}]",
     "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
      
        private void FilterProducts()
        {
            if (string.IsNullOrWhiteSpace(SearchText))
            {
                AvailableProducts = new ObservableCollection<ProductDto>(_allProducts);
            }
            else
            {
                var filtered = _allProducts
                    .Where(p => p.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                                p.Article.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                AvailableProducts = new ObservableCollection<ProductDto>(filtered);
            }
        }

       
        private void Cart_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
            {
                foreach (SaleItemDto item in e.NewItems)
                {
                    item.PropertyChanged += Item_PropertyChanged;
                }
            }
            if (e.OldItems != null)
            {
                foreach (SaleItemDto item in e.OldItems)
                {
                    item.PropertyChanged -= Item_PropertyChanged;
                }
            }
        }

        
        private void Item_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(SaleItemDto.Quantity))
            {
                RecalculateTotals();
            }
        }
        private void UpdateBatches()
        {
            AvailableBatches = new ObservableCollection<SupplyItemDto>(
                (SelectedProduct?.SupplyItems ?? new List<SupplyItemDto>())
                    .Where(si => si.QuantityRemain > 0)
                    .OrderBy(si => si.ExpiryDate ?? DateTime.MaxValue)); 

            SelectedBatch = AvailableBatches.FirstOrDefault();
        }
    }
}