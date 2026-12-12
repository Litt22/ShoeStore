using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ShoeStore
{
    public partial class Products
    {
        public ImageSource FullImagePath
        {
            get
            {
                string baseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                string path = Path.Combine(baseDir, "picture.png");

                if (!string.IsNullOrWhiteSpace(ImagePath))
                {
                    string customPath = Path.Combine(baseDir, ImagePath);
                    if (File.Exists(customPath)) path = customPath;
                }

                if (!File.Exists(path)) return null;

                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(path);
                bitmap.EndInit();
                bitmap.Freeze();
                return bitmap;
            }
        }

        public int TotalStock => ProductSizes.Sum(ps => ps.StockQuantity);

        public string AvailableSizesText => ProductSizes.Any()
            ? string.Join(", ", ProductSizes.OrderBy(ps => ps.AvailableSize).Select(ps => $"{ps.AvailableSize} ({ps.StockQuantity} шт.)"))
            : "Нет данных";

        public decimal FinalPrice => Discount > 0 ? Price * (100 - Discount) / 100m : Price;

        public Visibility HasDiscountVisibility => Discount > 0 ? Visibility.Visible : Visibility.Collapsed;

        
        public Brush CardBackground
        {
            get
            {
                if (TotalStock == 0)
                    return Brushes.LightBlue;
                if (Discount > 15)
                    return (SolidColorBrush)new BrushConverter().ConvertFrom("#2E8B57");
                return Brushes.White;
            }
        }

        public Brush CardForeground => (TotalStock > 0 && Discount > 15) ? Brushes.White : Brushes.Black;

        
    }
}

