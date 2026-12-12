using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ShoeStore
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            LoadBranding();
        }

        private void LoadBranding()
        {
            string imagesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            string logoPath = Path.Combine(imagesDir, "icon.png");
            string iconPath = Path.Combine(imagesDir, "icon.ico");

            if (File.Exists(logoPath))
                LogoImage.Source = new BitmapImage(new Uri(logoPath));
            if (File.Exists(iconPath))
                this.Icon = new BitmapImage(new Uri(iconPath));
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Введите логин и пароль для входа в систему.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var user = Core.Context.Users.FirstOrDefault(u => u.Login == login && u.Password == password);
            if (user == null)
            {
                MessageBox.Show("Неверный логин или пароль. Проверьте правильность введенных данных и повторите попытку.", "Ошибка авторизации", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            new ProductsWindow(user).Show();
            this.Close();
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            new ProductsWindow(null).Show();
            this.Close();
        }
    }
}
