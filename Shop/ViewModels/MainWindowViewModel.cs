using System.Windows;
using System.Windows.Input;
using Ninject;
using Shop.Core;
using Shop.Domain.Entities;
using Shop.Interfaces.Services;
using Shop.Views;

namespace Shop.ViewModels
{
    public class MainWindowViewModel : BaseViewModel
    {
        private User _currentUser;
        private object _currentView;

        public User CurrentUser
        {
            get => _currentUser;
            set
            {
                _currentUser = value;
                OnPropertyChanged();

                OnPropertyChanged(nameof(CanManageProducts));
                OnPropertyChanged(nameof(CanManageSupplies));
                OnPropertyChanged(nameof(CanManageLoyalty));
                OnPropertyChanged(nameof(CanViewReports));
                OnPropertyChanged(nameof(UserInfo));

                Navigate(CurrentSection ?? "Sale");
            }
        }

        public object CurrentView
        {
            get => _currentView;
            set { _currentView = value; OnPropertyChanged(); }
        }

        private string _currentSection;
        public string CurrentSection
        {
            get => _currentSection;
            set
            {
                _currentSection = value;
                OnPropertyChanged(nameof(CurrentSection));
            }
        }
        public string UserInfo => $"{CurrentUser?.FullName} ({CurrentUser?.Role?.Name})";

        
        public ICommand NavigateCommand { get; }

     
        public ICommand LogoutCommand { get; }

        
        public Visibility CanManageProducts => IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        public Visibility CanManageSupplies => IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        public Visibility CanManageLoyalty => IsAdmin ? Visibility.Visible : Visibility.Collapsed;
        public Visibility CanViewReports => IsAdmin ? Visibility.Visible : Visibility.Collapsed;

        private bool IsAdmin => CurrentUser?.Role?.Name?.ToLower() == "admin";

        public MainWindowViewModel()
        {
            NavigateCommand = new RelayCommand(Navigate);
            LogoutCommand = new RelayCommand(Logout);

           
            Navigate("Sale");
        }

        private void Navigate(object parameter)
        {
            
            if (parameter is string viewName)
            {
                CurrentSection = viewName;
                switch (viewName)
                {

                    case "Sale":
                        if (CurrentUser == null)
                        {
                            CurrentView = null;
                            return;
                        }

                        int cashierId = CurrentUser.Id;

                        var saleViewModel = new SaleViewModel(
                            App.Kernel.Get<ISaleService>(),
                            App.Kernel.Get<IProductService>(),
                            cashierId
                        );

                        var saleView = new SaleView();
                        saleView.DataContext = saleViewModel;
                        CurrentView = saleView;
                        break;

                       
                    case "Products":
                        var productsViewModel = App.Kernel.Get<ProductsViewModel>();
                        var productsView = new ProductsView();
                        productsView.DataContext = productsViewModel;
                        CurrentView = productsView;
                        break;
                    case "Supplies":
                        if (CurrentUser == null)
                        {
                            CurrentView = null;
                            return;
                        }

                        var suppliesViewModel = new SuppliesViewModel(
                            App.Kernel.Get<ISupplyService>()
                        );

                        var suppliesView = new SuppliesView();
                        suppliesView.DataContext = suppliesViewModel;
                        CurrentView = suppliesView;
                        break;
                    case "Loyalty":
                       
                        var loyaltyViewModel = App.Kernel.Get<LoyaltyViewModel>();
                        var loyaltyView = new LoyaltyView();
                        loyaltyView.DataContext = loyaltyViewModel;
                        CurrentView = loyaltyView;
                        break;
                    case "Reports":
                        var reportsViewModel = App.Kernel.Get<ReportsViewModel>();
                        var reportsView = new ReportsView();
                        reportsView.DataContext = reportsViewModel;
                        CurrentView = reportsView;
                        break;
                    case "Returns":
                        if (CurrentUser == null)
                        {
                            CurrentView = null;
                            return;
                        }

                        int returnCashierId = CurrentUser.Id;

                        var returnsViewModel = new ReturnsViewModel(
                            App.Kernel.Get<ISaleService>(),
                            returnCashierId
                        );

                        var returnsView = new ReturnsView();
                        returnsView.DataContext = returnsViewModel;
                        CurrentView = returnsView;
                        break;

                }
            }
        }

        private void Logout(object parameter)
        {
            Application.Current.Windows.OfType<Window>().SingleOrDefault(w => w is MainWindow)?.Close();
            var loginWindow = App.Kernel.Get<LoginWindow>();
            loginWindow.Show();
        }
    }
}