using ShoeShop.Models;
using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;

namespace ShoeShop.Pages
{
    /// <summary>
    /// Логика взаимодействия для DetailsDialog.xaml
    /// </summary>
    public partial class DetailsDialog : Window
    {
        private Products _item;
        private int _count = 1;
        private int _maxAvailableCount = 0;
        private Random _random = new Random();

        public DetailsDialog(Products item)
        {
            _item = item;

            InitializeComponent();

            MainGrid.DataContext = _item;

            AddressComboBox.ItemsSource = Core.ContextHome.Addresses.Include("Streets").ToList();

            // Вычисляем максимально доступное количество товара на складе из таблицы Inventory
            _maxAvailableCount = (int)Core.ContextHome.Inventory
                .Where(i => i.ProductID == _item.ID)
                .ToList()
                .Sum(i => i.Count ?? 0);

            Loaded += PageLoaded;
        }

        private void PlusBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_count >= _maxAvailableCount)
            {
                MessageBox.Show(
                    $"Нельзя выбрать больше {_maxAvailableCount} шт. — это максимальное количество данного товара на складе.",
                    "Ограничение количества",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                return;
            }

            _count++;
            PageLoaded(null, null);
        }

        private void MinusBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_count <= 1)
            {
                return;
            }

            _count--;
            PageLoaded(null, null);
        }

        private void PageLoaded(object sender, RoutedEventArgs e)
        {
            if (_maxAvailableCount <= 0)
            {
                CountTBlock.Text = "0";
                BuyBtn.IsEnabled = false;
                PlusBtn.IsEnabled = false;
                MinusBtn.IsEnabled = false;
            }
            else
            {
                CountTBlock.Text = _count.ToString();
            }
        }

        private void CloseBtn_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }

        private void BuyBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_maxAvailableCount <= 0 || _count > _maxAvailableCount)
            {
                MessageBox.Show(
                    $"Недостаточно товара на складе. Доступно для заказа: {_maxAvailableCount} шт.",
                    "Ошибка оформления",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                return;
            }

            if (AddressComboBox.SelectedItem is Addresses selectedAddress)
            {
                try
                {
                    var nextOrderId = (Core.ContextHome.Orders.Max(o => (double?)o.ID) ?? 0) + 1;
                    var newOrder = new Orders
                    {
                        ID = nextOrderId,
                        OrderDate = DateTime.Now,
                        DeliveryDate = DateTime.Now.AddDays(2),
                        PvzAddressID = selectedAddress.ID,
                        ClientID = Core.CurrentUser.ID,
                        AccessCode = _random.Next(100, 1000),
                        StatusID = 2,
                    };

                    var nextOrderDetailsId = (Core.ContextHome.OrderDetails.Max(o => (double?)o.ID) ?? 0) + 1;
                    var newOrderDetails = new OrderDetails
                    {
                        ID = nextOrderDetailsId,
                        OrderID = newOrder.ID,
                        ProductID = _item.ID,
                        Count = _count,
                    };

                    Core.ContextHome.Orders.Add(newOrder);
                    Core.ContextHome.OrderDetails.Add(newOrderDetails);

                    // Списываем купленное количество со склада в таблице Inventory
                    int remainingToDeduct = _count;
                    var inventoryRows = Core.ContextHome.Inventory
                        .Where(i => i.ProductID == _item.ID && i.Count > 0)
                        .ToList();

                    foreach (var row in inventoryRows)
                    {
                        if (remainingToDeduct <= 0) break;

                        int availableInRow = (int)(row.Count ?? 0);
                        int take = Math.Min(availableInRow, remainingToDeduct);
                        row.Count -= take;
                        remainingToDeduct -= take;
                    }

                    Core.ContextHome.SaveChanges();

                    MessageBox.Show(
                        $"Покупка совершена! Код получения: {newOrder.AccessCode}", 
                        "Успех",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information
                    );
                    this.DialogResult = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Ошибка при оформлении заказа: {ex.Message}", 
                        "Ошибка",
                        MessageBoxButton.OK, 
                        MessageBoxImage.Error
                    );
                }
            }
            else
            {
                MessageBox.Show("Пожалуйста, выберите адрес ПВЗ из списка!", 
                    "Ошибка", 
                    MessageBoxButton.OK, 
                    MessageBoxImage.Error
                );
            }
        }
    }
}
