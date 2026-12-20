using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using WSUniversalLib;

namespace ShoeStore
{
    public partial class ProductEditWindow : Window
    {
        private readonly Products _product;
        private string _selectedSourceImagePath;

        public ProductEditWindow(Products product)
        {
            InitializeComponent();
            _product = product;

            string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "icon.ico");
            if (File.Exists(iconPath))
                this.Icon = new BitmapImage(new Uri(iconPath));

            CategoryComboBox.ItemsSource = Core.Context.Categories.ToList();
            ManufacturerComboBox.ItemsSource = Core.Context.Manufacturers.ToList();
            SupplierComboBox.ItemsSource = Core.Context.Suppliers.ToList();

            if (_product != null)
            {
                Title = "Редактирование товара";
                IdPanel.Visibility = Visibility.Visible;
                IdTextBox.Text = _product.ProductID.ToString();
                ArticleTextBox.Text = _product.Article;
                NameTextBox.Text = _product.ProductName;
                CategoryComboBox.SelectedValue = _product.CategoryID;
                ManufacturerComboBox.SelectedValue = _product.ManufacturerID;
                SupplierComboBox.SelectedValue = _product.SupplierID;
                UnitTextBox.Text = _product.Unit;
                SizeRangeTextBox.Text = _product.SizeRange;
                PriceTextBox.Text = _product.Price.ToString("F2");
                DiscountTextBox.Text = _product.Discount.ToString();
                DescriptionTextBox.Text = _product.Description;
                ProductImage.Source = _product.FullImagePath;

                var firstSize = _product.ProductSizes.FirstOrDefault();
                if (firstSize != null)
                {
                    AvailableSizeTextBox.Text = firstSize.AvailableSize.ToString();
                    StockTextBox.Text = firstSize.StockQuantity.ToString();
                }
                else
                {
                    StockTextBox.Text = "0";
                }
            }
            else
            {
                Title = "Добавление товара";
                SetImagePreview(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "picture.png"));
            }
        }

        private void SetImagePreview(string path)
        {
            if (!File.Exists(path)) return;
            BitmapImage bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(path);
            bitmap.EndInit();
            bitmap.Freeze();
            ProductImage.Source = bitmap;
        }

        private void SelectImage_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog { Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
            if (dlg.ShowDialog() == true)
            {
                _selectedSourceImagePath = dlg.FileName;
                SetImagePreview(_selectedSourceImagePath);
            }
        }

        private string SaveResizedImage(string sourcePath, string oldFileName)
        {
            string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            Directory.CreateDirectory(imagesDir);
            string newFileName = Guid.NewGuid().ToString("N") + ".jpg";
            string destPath = Path.Combine(imagesDir, newFileName);

            using (var srcImage = Image.FromFile(sourcePath))
            using (var resized = new Bitmap(300, 200))
            using (var graphics = Graphics.FromImage(resized))
            {
                graphics.DrawImage(srcImage, 0, 0, 300, 200);
                resized.Save(destPath, ImageFormat.Jpeg);
            }

            if (!string.IsNullOrEmpty(oldFileName))
            {
                try
                {
                    string oldPath = Path.Combine(imagesDir, oldFileName);
                    if (File.Exists(oldPath)) File.Delete(oldPath);
                }
                catch { }
            }

            return newFileName;
        }

        private void CalculateButton_Click(object sender, RoutedEventArgs e)
        {
            if (CategoryComboBox.SelectedValue == null || SupplierComboBox.SelectedValue == null)
            {
                MessageBox.Show("Выберите категорию товара и поставщика для расчёта закупки.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(StockTextBox.Text, out int count) ||
                !float.TryParse(PriceTextBox.Text.Replace('.', ','), out float price) ||
                !float.TryParse(DiscountTextBox.Text.Replace('.', ','), out float discount))
            {
                MessageBox.Show("Проверьте корректность числовых полей: количество, цена и скидка.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            int categoryId = (int)CategoryComboBox.SelectedValue;
            int supplierId = (int)SupplierComboBox.SelectedValue;

            int orderVolume = Calculation.GetQuantityForOrder(categoryId, supplierId, count, price, discount);

            if (orderVolume == -1)
            {
                MessageBox.Show("Расчёт невозможен: переданы некорректные параметры (количество и цена должны быть больше 0, скидка от 0 до 99%).", "Ошибка расчёта", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show($"Необходимый объём закупки с учётом страхового запаса: {orderVolume} усл. ед.", "Результат расчёта закупки", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string article = ArticleTextBox.Text.Trim();
            string name = NameTextBox.Text.Trim();
            string unit = UnitTextBox.Text.Trim();
            string sizeRange = SizeRangeTextBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(article) || string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(unit) || CategoryComboBox.SelectedValue == null ||
                ManufacturerComboBox.SelectedValue == null || SupplierComboBox.SelectedValue == null)
            {
                MessageBox.Show("Заполните все обязательные поля и выберите значения из списков.", "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (article.Length > 20 || name.Length > 150 || unit.Length > 20 || sizeRange.Length > 20)
            {
                MessageBox.Show("Превышена допустимая длина текста (Артикул, ед. изм. и размерный ряд — до 20 символов, Наименование — до 150).", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            int currentId = _product?.ProductID ?? 0;
            if (Core.Context.Products.Any(p => p.Article == article && p.ProductID != currentId))
            {
                MessageBox.Show("Товар с таким артикулом уже существует в базе данных.", "Ошибка валидации", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!int.TryParse(AvailableSizeTextBox.Text, out int availSize) || availSize <= 0)
            {
                MessageBox.Show("Доступный размер должен быть целым положительным числом.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!decimal.TryParse(PriceTextBox.Text.Replace('.', ','), out decimal price) || price < 0 || price > 99999999.99m)
            {
                MessageBox.Show("Цена должна быть числом от 0 до 99 999 999,99 руб.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!int.TryParse(StockTextBox.Text, out int stock) || stock < 0)
            {
                MessageBox.Show("Количество на складе не может принимать отрицательные значения.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (!int.TryParse(DiscountTextBox.Text, out int discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть целым числом от 0 до 100.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Products target = _product ?? new Products();
            if (_product == null) Core.Context.Products.Add(target);

            target.Article = article;
            target.ProductName = name;
            target.CategoryID = (int)CategoryComboBox.SelectedValue;
            target.ManufacturerID = (int)ManufacturerComboBox.SelectedValue;
            target.SupplierID = (int)SupplierComboBox.SelectedValue;
            target.Unit = unit;
            target.SizeRange = sizeRange;
            target.Price = price;
            target.Discount = discount;
            target.Description = DescriptionTextBox.Text.Trim();

            if (!string.IsNullOrEmpty(_selectedSourceImagePath))
            {
                target.ImagePath = SaveResizedImage(_selectedSourceImagePath, target.ImagePath);
            }

            var sizeEntry = target.ProductSizes.FirstOrDefault(ps => ps.AvailableSize == availSize)
                            ?? target.ProductSizes.FirstOrDefault();
            if (sizeEntry == null)
            {
                target.ProductSizes.Add(new ProductSizes
                {
                    AvailableSize = availSize,
                    StockQuantity = stock
                });
            }
            else
            {
                sizeEntry.AvailableSize = availSize;
                sizeEntry.StockQuantity = stock;
            }
            Core.Context.SaveChanges();
            MessageBox.Show("Данные товара успешно сохранены.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close();
        }
        private void CancelButton_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}