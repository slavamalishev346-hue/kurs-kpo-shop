using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Ninject;
using Shop.Interfaces.Services;
using Shop.ViewModels;

namespace Shop.Views
{
    /// <summary>
    /// Логика взаимодействия для SupplyEditWindow.xaml
    /// </summary>
    public partial class SupplyEditWindow : Window
    {
        public SupplyEditWindow()
        {
            InitializeComponent();

            var vm = new SupplyEditViewModel(
                App.Kernel.Get<ISupplyService>(),
                App.Kernel.Get<IProductService>());

            DataContext = vm;

            vm.CloseRequested += result =>
            {
                DialogResult = result;
                Close();
            };
        }
    }
}
