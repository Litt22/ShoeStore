using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace ShoeStore
{
    public partial class OrdersWindow : Window
    {
        private readonly Users _currentUser;

        public OrdersWindow(Users user)
        {
            InitializeComponent();
            _currentUser = user;

            string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "icon.ico");
            if (File.Exists(iconPath))
                this.Icon = new BitmapImage(new Uri(iconPath));

            if (_currentUser?.RoleID == 1)
                AdminOrdersPanel.Visibility = Visibility.Visible;

            LoadOrders();
        }

        private void LoadOrders()
        {
            OrdersListBox.ItemsSource = null;
            OrdersListBox.ItemsSource = Core.Context.Orders.ToList();
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            var win = new OrderEditWindow(null);
            win.Closed += (s, args) => LoadOrders();
            win.ShowDialog();
        }

        private void OrdersListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_currentUser?.RoleID != 1) return;
            if (OrdersListBox.SelectedItem is Orders selected)
            {
                var win = new OrderEditWindow(selected);
                win.Closed += (s, args) => LoadOrders();
                win.ShowDialog();
            }
        }

        private void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (!(OrdersListBox.SelectedItem is Orders selected))
            {
                MessageBox.Show("Выберите заказ для удаления.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show("Вы действительно хотите удалить выбранный заказ?", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            Core.Context.Orders.Remove(selected);
            Core.Context.SaveChanges();
            LoadOrders();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            new ProductsWindow(_currentUser).Show();
            this.Close();
        }
    }
}
