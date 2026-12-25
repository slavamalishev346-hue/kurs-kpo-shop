using System;
using System.Windows;
using Ninject;
using Shop.DI;

namespace Shop
{
    public partial class App : Application
    {
      
        public static IKernel Kernel { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += (sender, args) =>
            {
                MessageBox.Show(
                    "Произошла непредвиденная ошибка: " + (args.Exception.InnerException?.Message ?? args.Exception.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };

            AppDomain.CurrentDomain.UnhandledException += (sender, args) =>
            {
                if (args.ExceptionObject is Exception ex)
                {
                    MessageBox.Show(
                        "Критическая ошибка: " + (ex.InnerException?.Message ?? ex.Message),
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };

            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

            //  ядро Ninject
            Kernel = new StandardKernel();

            
            Kernel.Load(new DalModule());
            Kernel.Load(new BllModule());

            
            var loginWindow = Kernel.Get<LoginWindow>();
            loginWindow.Show();
        }
    }
}