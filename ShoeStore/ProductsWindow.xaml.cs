using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace ShoeStore
{
    public partial class ProductsWindow : Window
    {
        private readonly Users _currentUser;
        private List<Products> _allProducts = new List<Products>();
        private bool _isEditWindowOpen = false;

        public ProductsWindow(Users user)
        {
            InitializeComponent();
            _currentUser = user;
            LoadBranding();
            SetupPermissions();
            LoadSuppliers();
            LoadProducts();
        }

        private void LoadBranding()
        {
            string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            string logoPath = Path.Combine(imagesDir, "logo.png");
            string iconPath = Path.Combine(imagesDir, "icon.ico");

            if (File.Exists(logoPath))
                LogoImage.Source = new BitmapImage(new Uri(logoPath));
            if (File.Exists(iconPath))
                this.Icon = new BitmapImage(new Uri(iconPath));
        }

        private void SetupPermissions()
        {
            if (_currentUser == null)
            {
                UserFullNameText.Text = "Гость";
                return;
            }

            UserFullNameText.Text = _currentUser.FullName;

            if (_currentUser.RoleID == 1 || _currentUser.RoleID == 2)
            {
                FilterPanel.Visibility = Visibility.Visible;
                OrdersButton.Visibility = Visibility.Visible;
            }

            if (_currentUser.RoleID == 1)
            {
                AddProductButton.Visibility = Visibility.Visible;
                DeleteProductButton.Visibility = Visibility.Visible;
            }
        }

        private void LoadSuppliers()
        {
            var items = new List<string> { "Все поставщики" };
            items.AddRange(Core.Context.Suppliers.Select(s => s.SupplierName).OrderBy(n => n));
            SupplierFilterComboBox.ItemsSource = items;
            SupplierFilterComboBox.SelectedIndex = 0;
        }

        public void LoadProducts()
        {
            _allProducts = Core.Context.Products.ToList();
            ApplyFilters();
        }

        private void FilterChanged(object sender, EventArgs e)
        {
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (_allProducts == null || ProductsListBox == null) return;

            IEnumerable<Products> filtered = _allProducts;

            string search = SearchTextBox?.Text.Trim().ToLower() ?? "";
            if (!string.IsNullOrEmpty(search))
            {
                filtered = filtered.Where(p =>
                    (p.ProductName != null && p.ProductName.ToLower().Contains(search)) ||
                    (p.Article != null && p.Article.ToLower().Contains(search)) ||
                    (p.Unit != null && p.Unit.ToLower().Contains(search)) ||
                    (p.SizeRange != null && p.SizeRange.ToLower().Contains(search)) ||
                    (p.AvailableSizesText != null && p.AvailableSizesText.ToLower().Contains(search)) ||
                    (p.Description != null && p.Description.ToLower().Contains(search)) ||
                    (p.Categories?.CategoryName != null && p.Categories.CategoryName.ToLower().Contains(search)) ||
                    (p.Manufacturers?.ManufacturerName != null && p.Manufacturers.ManufacturerName.ToLower().Contains(search)) ||
                    (p.Suppliers?.SupplierName != null && p.Suppliers.SupplierName.ToLower().Contains(search))
                );
            }

            if (SupplierFilterComboBox != null && SupplierFilterComboBox.SelectedIndex > 0)
            {
                string selectedSupplier = SupplierFilterComboBox.SelectedItem.ToString();
                filtered = filtered.Where(p => p.Suppliers?.SupplierName == selectedSupplier);
            }

            if (SortComboBox != null)
            {
                switch (SortComboBox.SelectedIndex)
                {
                    case 1: filtered = filtered.OrderBy(p => p.TotalStock); break;
                    case 2: filtered = filtered.OrderByDescending(p => p.TotalStock); break;
                }
            }

            ProductsListBox.ItemsSource = null;
            ProductsListBox.ItemsSource = filtered.ToList();
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            OpenProductEditWindow(null);
        }

        private void ProductsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_currentUser?.RoleID != 1) return;
            if (ProductsListBox.SelectedItem is Products selectedProduct)
            {
                OpenProductEditWindow(selectedProduct);
            }
        }

        private void OpenProductEditWindow(Products product)
        {
            if (_isEditWindowOpen)
            {
                MessageBox.Show("Окно добавления/редактирования товара уже открыто. Закройте его перед открытием нового.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _isEditWindowOpen = true;
            var editWindow = new ProductEditWindow(product);
            editWindow.Closed += (s, args) =>
            {
                _isEditWindowOpen = false;
                LoadProducts();
            };
            editWindow.Show();
        }

        private void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(ProductsListBox.SelectedItem is Products selected))
            {
                MessageBox.Show("Выберите товар из списка для удаления.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show($"Вы действительно хотите удалить товар «{selected.ProductName}»?", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            if (Core.Context.OrderItems.Any(oi => oi.ProductID == selected.ProductID))
            {
                MessageBox.Show("Невозможно удалить товар, так как он присутствует в заказе.", "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            string oldImg = selected.ImagePath;
            Core.Context.Products.Remove(selected);
            Core.Context.SaveChanges();

            LoadProducts();

            if (!string.IsNullOrEmpty(oldImg))
            {
                try
                {
                    string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", oldImg);
                    if (File.Exists(path)) File.Delete(path);
                }
                catch { }
            }
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            new OrdersWindow(_currentUser).Show();
            this.Close();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            this.Close();
        }
    }
}
