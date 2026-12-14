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

namespace ShoeShop.Pages
{
    /// <summary>
    /// Логика взаимодействия для OrderEditDialog.xaml
    /// </summary>
    public partial class OrderEditDialog : Window
    {
        private Orders _currentOrder;

        public OrderEditDialog(Orders order)
        {
            InitializeComponent();
            _currentOrder = order;

            StatusComboBox.ItemsSource = Core.ContextHome.Statuses.ToList();
            AddressComboBox.ItemsSource = Core.ContextHome.Addresses.ToList();

            if (_currentOrder != null)
            {
                ArticleTBox.Text = _currentOrder.AccessCode.ToString();
                StatusComboBox.SelectedValue = _currentOrder.StatusID;
                AddressComboBox.SelectedValue = _currentOrder.PvzAddressID;
                OrderDatePicker.SelectedDate = _currentOrder.OrderDate;
                DeliveryDatePicker.SelectedDate = _currentOrder.DeliveryDate;
            }
            else
            {
                OrderDatePicker.SelectedDate = DateTime.Now;
            }
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_currentOrder == null)
                {
                    _currentOrder = new Orders();

                    if (Core.ContextHome.Orders.Any())
                        _currentOrder.ID = Core.ContextHome.Orders.Max(o => o.ID) + 1;
                    else
                        _currentOrder.ID = 1; 

                    Core.ContextHome.Orders.Add(_currentOrder);
                    _currentOrder.ClientID = Core.CurrentUser.ID;
                }

                if (double.TryParse(ArticleTBox.Text, out double parsedCode))
                {
                    _currentOrder.AccessCode = parsedCode;
                }
                else
                {
                    MessageBox.Show(
                        "Артикул должен быть числом!",
                        "Ошибка ввода", 
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                    return;
                }

                if (StatusComboBox.SelectedValue != null)
                    _currentOrder.StatusID = Convert.ToDouble(StatusComboBox.SelectedValue);
                else
                {
                    MessageBox.Show(
                        "Выберите статус заказа!", 
                        "Ошибка",
                        MessageBoxButton.OK, 
                        MessageBoxImage.Warning
                    );
                    return;
                }

                if (AddressComboBox.SelectedValue != null)
                    _currentOrder.PvzAddressID = Convert.ToDouble(AddressComboBox.SelectedValue);
                else
                {
                    MessageBox.Show(
                        "Выберите адрес выдачи!", 
                        "Ошибка", 
                        MessageBoxButton.OK, 
                        MessageBoxImage.Warning
                    );
                    return;
                }

                _currentOrder.OrderDate = OrderDatePicker.SelectedDate;
                _currentOrder.DeliveryDate = DeliveryDatePicker.SelectedDate;

                Core.ContextHome.SaveChanges();

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Общая ошибка:\n" + ex.Message, 
                    "Ошибка", 
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }
    }
}
