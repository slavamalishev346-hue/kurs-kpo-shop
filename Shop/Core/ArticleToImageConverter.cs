using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace Shop.Core
{
    public class ArticleToImageConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {

            string basePath = AppDomain.CurrentDomain.BaseDirectory;

         
            if (value is string article && !string.IsNullOrEmpty(article))
            {
                string filePath = Path.Combine(basePath, "Images", "Products", $"{article}.jpg");
                if (File.Exists(filePath))
                    return LoadImage(filePath);
            }

            string noImagePath = Path.Combine(basePath, "Images", "Products", "no_image.png");
            if (File.Exists(noImagePath))
                return LoadImage(noImagePath);

            return null;
        }

        // Загружает картинку сразу в память и закрывает файл, чтобы его можно было перезаписать
        private static BitmapImage LoadImage(string filePath)
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            bitmap.UriSource = new Uri(filePath, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}