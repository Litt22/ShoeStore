using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ShoeStore
{
    public partial class OrderEditWindow : Window
    {
        private readonly Orders _order;

        public OrderEditWindow(Orders order)
        {
            InitializeComponent();
            _order = order;

            string iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "icon.ico");
            if (File.Exists(iconPath))
                this.Icon = new BitmapImage(new Uri(iconPath));

            ProductComboBox.ItemsSource = Core.Context.Products.ToList();
            StatusComboBox.ItemsSource = Core.Context.OrderStatuses.ToList();
            PickupComboBox.ItemsSource = Core.Context.PickupPoints.ToList();

            if (_order != null)
            {
                Title = "Редактирование заказа";
                StatusComboBox.SelectedValue = _order.StatusID;
                PickupComboBox.SelectedValue = _order.PickupPointID;
                OrderDatePicker.SelectedDate = _order.OrderDate;
                DeliveryDatePicker.SelectedDate = _order.DeliveryDate;

                var firstItem = _order.OrderItems.FirstOrDefault();
                if (firstItem != null)
                {
                    ProductComboBox.SelectedValue = firstItem.ProductID;
                    QuantityTextBox.Text = firstItem.Quantity.ToString();
                }
            }
            else
            {
                Title = "Добавление заказа";
                OrderDatePicker.SelectedDate = DateTime.Today;
                DeliveryDatePicker.SelectedDate = DateTime.Today.AddDays(3);
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductComboBox.SelectedValue == null || StatusComboBox.SelectedValue == null ||
                PickupComboBox.SelectedValue == null || !OrderDatePicker.SelectedDate.HasValue ||
                !DeliveryDatePicker.SelectedDate.HasValue || !int.TryParse(QuantityTextBox.Text, out int qty) || qty <= 0)
            {
                MessageBox.Show("Проверьте корректность заполнения всех полей заказа.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Orders target = _order ?? new Orders { PickupCode = new Random().Next(100, 999) };
            if (_order == null)
            {
                Core.Context.Orders.Add(target);
            }
            else
            {
                Core.Context.OrderItems.RemoveRange(target.OrderItems.ToList());
            }

            target.StatusID = (int)StatusComboBox.SelectedValue;
            target.PickupPointID = (int)PickupComboBox.SelectedValue;
            target.OrderDate = OrderDatePicker.SelectedDate.Value;
            target.DeliveryDate = DeliveryDatePicker.SelectedDate.Value;

            target.OrderItems.Add(new OrderItems
            {
                ProductID = (int)ProductComboBox.SelectedValue,
                Quantity = qty
            });

            Core.Context.SaveChanges();
            MessageBox.Show("Данные заказа успешно сохранены.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            this.Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}
