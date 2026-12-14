using ShoeShop.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ShoeShop.Pages
{
    public partial class MarketPage : Page
    {
        private static bool _isEditWindowOpen = false;

        private class ProductDisplayItem
        {
            public Products Product { get; set; }
            public double TotalQuantity { get; set; }
            public bool IsHighDiscount { get; set; }
            public ImageSource DisplayImage { get; set; }
        }

        public MarketPage()
        {
            InitializeComponent();
            Loaded += PageLoaded;
        }

        private void PageLoaded(object sender, RoutedEventArgs e)
        {
            SetupAccessByRole();
            LoadDealers();
            UpdateProductsList();
        }

        private void SetupAccessByRole()
        {
            string roleName = Core.CurrentUser?.Roles?.Name?.ToLower() ?? "";

            FilterPanel.Visibility = (roleName.Contains("менеджер") || roleName.Contains("администратор"))
                ? Visibility.Visible
                : Visibility.Collapsed;

            AdminPanel.Visibility = roleName.Contains("администратор")
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void LoadDealers()
        {
            var dealers = new List<Dealers> { new Dealers { ID = 0, Name = "Все поставщики" } };
            dealers.AddRange(Core.ContextHome.Dealers.ToList());
            DealerComboBox.ItemsSource = dealers;
            DealerComboBox.SelectedIndex = 0;
        }

        private ImageSource LoadImageSafely(string imagePath)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(imagePath))
                {
                    if (File.Exists(imagePath))
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.UriSource = new Uri(imagePath, UriKind.Absolute);
                        bmp.EndInit();
                        bmp.Freeze();
                        return bmp;
                    }

                    return new BitmapImage(new Uri($"pack://application:,,,/Pages/{imagePath}", UriKind.Absolute));
                }
            }
            catch { }

            return new BitmapImage(new Uri("pack://application:,,,/Images/picture.png", UriKind.Absolute));
        }

        private void UpdateProductsList()
        {
            try
            {
                var products = Core.ContextHome.Products
                    .Include(p => p.Categories)
                    .Include(p => p.Manufacturers)
                    .Include(p => p.Dealers)
                    .Include(p => p.ProductTypes)
                    .Include(p => p.Inventory)
                    .ToList();

                var items = products.Select(p => new ProductDisplayItem
                {
                    Product = p,
                    TotalQuantity = p.Inventory.Sum(i => i.Count ?? 0),
                    IsHighDiscount = (p.Discount ?? 0) > 15,
                    DisplayImage = LoadImageSafely(p.Image)
                }).AsEnumerable();

                string search = SearchTBox.Text?.Trim().ToLower();
                if (!string.IsNullOrEmpty(search))
                {
                    items = items.Where(x =>
                        (x.Product.Article != null && x.Product.Article.ToLower().Contains(search)) ||
                        (x.Product.Description != null && x.Product.Description.ToLower().Contains(search)) ||
                        (x.Product.Unit != null && x.Product.Unit.ToLower().Contains(search)) ||
                        (x.Product.SizeRange != null && x.Product.SizeRange.ToLower().Contains(search)) ||
                        (x.Product.Categories?.Name != null && x.Product.Categories.Name.ToLower().Contains(search)) ||
                        (x.Product.Manufacturers?.Name != null && x.Product.Manufacturers.Name.ToLower().Contains(search)) ||
                        (x.Product.Dealers?.Name != null && x.Product.Dealers.Name.ToLower().Contains(search)) ||
                        (x.Product.ProductTypes?.Name != null && x.Product.ProductTypes.Name.ToLower().Contains(search))
                    );
                }

                if (DealerComboBox.SelectedItem is Dealers selectedDealer && selectedDealer.ID != 0)
                {
                    items = items.Where(x => x.Product.DealerID == selectedDealer.ID);
                }

                if (SortComboBox.SelectedIndex == 1)
                {
                    items = items.OrderBy(x => x.TotalQuantity);
                }
                else if (SortComboBox.SelectedIndex == 2)
                {
                    items = items.OrderByDescending(x => x.TotalQuantity);
                }

                ProductsListBox.ItemsSource = items.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка при обновлении списка товаров: {ex.Message}", 
                    "Ошибка", 
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void FilterChanged(object sender, EventArgs e)
        {
            if (IsLoaded) UpdateProductsList();
        }

        private void ProductsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListBox listBox && listBox.SelectedItem is ProductDisplayItem selectedItem)
            {
                Products selectedProduct = selectedItem.Product;
                string roleName = Core.CurrentUser?.Roles?.Name?.ToLower() ?? "";

                if (roleName.Contains("администратор"))
                {
                    OpenProductEditor(selectedProduct);
                    return;
                }

                if (Core.CurrentUser == null)
                {
                    MessageBox.Show(
                        "Войдите в аккаунт, чтобы купить товар.",
                        "Отказано в доступе",
                        MessageBoxButton.OK, 
                        MessageBoxImage.Error
                    );
                    return;
                }

                var detailsWindow = new DetailsDialog(selectedProduct);
                detailsWindow.ShowDialog();
                UpdateProductsList();
            }
        }

        private void AddProductBtn_Click(object sender, RoutedEventArgs e)
        {
            OpenProductEditor(null);
        }

        private void OpenProductEditor(Products product)
        {
            if (_isEditWindowOpen)
            {
                MessageBox.Show(
                    "Окно редактирования товара уже открыто. Закройте текущее окно перед открытием нового.", 
                    "Предупреждение", 
                    MessageBoxButton.OK, 
                    MessageBoxImage.Warning
                );
                return;
            }

            try
            {
                _isEditWindowOpen = true;
                var editWindow = new ProductEditDialog(product);
                if (editWindow.ShowDialog() == true)
                {
                    UpdateProductsList();
                }
            }
            finally
            {
                _isEditWindowOpen = false;
            }
        }

        private void DeleteProductBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!(ProductsListBox.SelectedItem is ProductDisplayItem selectedItem))
            {
                MessageBox.Show(
                    "Выберите товар из списка, который хотите удалить.", 
                    "Информация", 
                    MessageBoxButton.OK, 
                    MessageBoxImage.Information
                );
                return;
            }

            Products selectedProduct = selectedItem.Product;

            if (Core.ContextHome.OrderDetails.Any(od => od.ProductID == selectedProduct.ID))
            {
                MessageBox.Show(
                    "Невозможно удалить выбранный товар, так как он присутствует в оформленных заказах.", 
                    "Удаление запрещено",
                    MessageBoxButton.OK, 
                    MessageBoxImage.Error
                );
                return;
            }

            var result = MessageBox.Show(
                $"Вы действительно хотите безвозвратно удалить товар «{selectedProduct.Article}»?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning
            );

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    string imageToDelete = selectedProduct.Image;

                    var invItems = Core.ContextHome.Inventory.Where(i => i.ProductID == selectedProduct.ID).ToList();
                    foreach (var item in invItems)
                    {
                        Core.ContextHome.Inventory.Remove(item);
                    }

                    Core.ContextHome.Products.Remove(selectedProduct);
                    Core.ContextHome.SaveChanges();

                    UpdateProductsList();

                    if (!string.IsNullOrWhiteSpace(imageToDelete) && File.Exists(imageToDelete))
                    {
                        File.Delete(imageToDelete);
                    }

                    MessageBox.Show(
                        "Товар успешно удалён из базы данных.", 
                        "Информация",
                        MessageBoxButton.OK, 
                        MessageBoxImage.Information
                    );
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Ошибка при удалении товара: {ex.Message}", 
                        "Ошибка", 
                        MessageBoxButton.OK, 
                        MessageBoxImage.Error
                    );
                }
            }
        }
        private void CheckOrders_Click(object sender, RoutedEventArgs e)
        {
            OrdersDialog ordersWindow = new OrdersDialog()
            {
                Owner = Application.Current.MainWindow,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            ordersWindow.ShowDialog();
        }
    }
}
