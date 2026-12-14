using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ShoeShop.Pages
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        private void LogInUser_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LoginTBox.Text) || string.IsNullOrWhiteSpace(PasswordTBox.Text))
            {
                MessageBox.Show( 
                    "Введите логин и пароль для входа в систему.", 
                    "Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                return;
            }

            try
            {
                var user = Core.ContextHome.Users.FirstOrDefault(x => x.Login.ToLower() == LoginTBox.Text.ToLower().Trim());

                if (user == null || user.Password != PasswordTBox.Text.Trim())
                {
                    MessageBox.Show(
                        "Неверный логин или пароль. Проверьте правильность введённых данных.", 
                        "Ошибка авторизации", 
                        MessageBoxButton.OK, 
                        MessageBoxImage.Error
                    );
                    return;
                }

                Core.CurrentUser = user;

                if (Application.Current.MainWindow is MainWindow mainWindow)
                {
                    mainWindow.SetUserFullName($"{user.SurName} {user.Name} ({user.Roles?.Name})");
                    mainWindow.MainFrame.Navigate(new MarketPage());
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка подключения к базе данных: {ex.Message}", 
                    "Ошибка", 
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void LogInGuest_Click(object sender, RoutedEventArgs e)
        {
            Core.CurrentUser = null;
            if (Application.Current.MainWindow is MainWindow mainWindow)
            {
                mainWindow.SetUserFullName("Гость");
            }
            this.NavigationService.Navigate(new MarketPage());
        }
    }
}
