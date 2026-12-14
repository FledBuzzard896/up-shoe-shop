using ShoeShop.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Microsoft.EntityFrameworkCore;

namespace ShoeShop.Pages
{
    /// <summary>
    /// Логика взаимодействия для OrdersDialog.xaml
    /// </summary>
    public partial class OrdersDialog : Window
    {
        public OrdersDialog()
        {
            InitializeComponent();
            LoadData();

            if (Core.CurrentUser == null || Core.CurrentUser.RoleID != 1)
            {
                AdminPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void LoadData()
        {
            OrdersListBox.ItemsSource = Core.ContextHome.Orders
                .Include(o => o.Statuses)
                .Include(o => o.Addresses)
                .Include("Addresses.Streets") 
                .ToList();
        }

        private void OrdersListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            string roleName = Core.CurrentUser?.Roles?.Name?.ToLower() ?? "";

            if (roleName.Contains("администратор") && OrdersListBox.SelectedItem is Orders selectedOrder)
            {
                var editWindow = new OrderEditDialog(selectedOrder);
                if (editWindow.ShowDialog() == true)
                {
                    LoadData();
                }
            }
            else if (OrdersListBox.SelectedItem is Orders)
            {
                MessageBox.Show(
                    "Только администратор может редактировать заказы.", 
                    "Отказано в доступе",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
        }

        private void AddOrderBtn_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new OrderEditDialog(null);
            if (editWindow.ShowDialog() == true)
            {
                LoadData();
            }
        }

        private void DeleteOrderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersListBox.SelectedItem is Orders selectedOrder)
            {
                var result = MessageBox.Show(
                    $"Удалить заказ {selectedOrder.AccessCode}?", 
                    "Подтверждение", 
                    MessageBoxButton.YesNo
                );
                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        var orderDetails = Core.ContextHome.OrderDetails.Where(od => od.OrderID == selectedOrder.ID).ToList();
                        if (orderDetails.Any())
                        {
                            foreach (var detail in orderDetails)
                            {
                                Core.ContextHome.OrderDetails.Remove(detail);
                            }
                        }

                        Core.ContextHome.Orders.Remove(selectedOrder);

                        Core.ContextHome.SaveChanges();

                        LoadData();
                    }
                    catch (System.Exception ex)
                    {
                        MessageBox.Show(
                            "Ошибка при удалении: " + ex.Message, 
                            "Ошибка",
                            MessageBoxButton.OK, 
                            MessageBoxImage.Error
                        );
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите заказ в списке для удаления.", "Внимание");
            }
        }
    }
}
