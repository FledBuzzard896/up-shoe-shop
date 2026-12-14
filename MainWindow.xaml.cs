using ShoeShop.Pages;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace ShoeShop
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigated += MainFrame_Navigated;
            MainFrame.Navigate(new LoginPage());
        }

        private void MainFrame_Navigated(object sender, NavigationEventArgs e)
        {
            // Обновляем заголовок главного окна в соответствии с текущей страницей
            if (e.Content is Page page && !string.IsNullOrWhiteSpace(page.Title))
            {
                this.Title = $"ShoeShop — {page.Title}";
            }

            // Показываем кнопку «Назад», если есть история переходов и это не экран входа
            BackButton.Visibility = (MainFrame.CanGoBack && !(e.Content is LoginPage))
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        public void SetUserFullName(string fullName)
        {
            UserFullNameTextBlock.Text = $"Пользователь: {fullName}";
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (MainFrame.CanGoBack)
            {
                MainFrame.GoBack();
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            Core.CurrentUser = null;
            UserFullNameTextBlock.Text = "Пользователь: Гость";
            MainFrame.Navigate(new LoginPage());
        }
    }
}
