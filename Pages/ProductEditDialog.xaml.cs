using Microsoft.Win32;
using ShoeShop.Models;
using System;
using System.Collections.Generic;
using System.IO;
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
    /// Логика взаимодействия для ProductEditDialog.xaml
    /// </summary>
    public partial class ProductEditDialog : Window
    {
        private Products _currentProduct;
        private bool _isNew;
        private string _selectedNewImagePath = null;

        public ProductEditDialog(Products product)
        {
            InitializeComponent();

            _currentProduct = product;
            _isNew = (product == null);

            TypeComboBox.ItemsSource = Core.ContextHome.ProductTypes.ToList();
            CategoryComboBox.ItemsSource = Core.ContextHome.Categories.ToList();
            ManufacturerComboBox.ItemsSource = Core.ContextHome.Manufacturers.ToList();
            DealerComboBox.ItemsSource = Core.ContextHome.Dealers.ToList();

            InitForm();
        }

        private void InitForm()
        {
            if (_isNew)
            {
                this.Title = "Добавление нового товара";
                IdPanel.Visibility = Visibility.Collapsed;
                PreviewImage.Source = new BitmapImage(new Uri("pack://application:,,,/Images/picture.png"));
            }
            else
            {
                this.Title = "Редактирование товара";

                IdPanel.Visibility = Visibility.Visible;
                IdTBox.Text = _currentProduct.ID.ToString();
                ArticleTBox.Text = _currentProduct.Article;

                TypeComboBox.SelectedItem = Core.ContextHome.ProductTypes.FirstOrDefault(t => t.ID == _currentProduct.TypeID);
                CategoryComboBox.SelectedItem = Core.ContextHome.Categories.FirstOrDefault(c => c.ID == _currentProduct.CategoryID);
                ManufacturerComboBox.SelectedItem = Core.ContextHome.Manufacturers.FirstOrDefault(m => m.ID == _currentProduct.ManufacturerID);
                DealerComboBox.SelectedItem = Core.ContextHome.Dealers.FirstOrDefault(d => d.ID == _currentProduct.DealerID);

                DescriptionTBox.Text = _currentProduct.Description;
                PriceTBox.Text = _currentProduct.Price?.ToString();
                UnitTBox.Text = _currentProduct.Unit;
                DiscountTBox.Text = (_currentProduct.Discount ?? 0).ToString();

                double totalCount = Core.ContextHome.Inventory.Where(i => i.ProductID == _currentProduct.ID).ToList().Sum(i => i.Count ?? 0);
                QuantityTBox.Text = totalCount.ToString();

                LoadPreviewImage(_currentProduct.Image);
            }
        }
        private void LoadPreviewImage(string imagePath)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(imagePath))
                {
                    if (imagePath.StartsWith("pack://"))
                    {
                        PreviewImage.Source = new BitmapImage(new Uri(imagePath));
                        return;
                    }
                    if (File.Exists(imagePath))
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.CacheOption = BitmapCacheOption.OnLoad;
                        bmp.UriSource = new Uri(imagePath, UriKind.Absolute);
                        bmp.EndInit();
                        bmp.Freeze();
                        PreviewImage.Source = bmp;
                        return;
                    }
                    PreviewImage.Source = new BitmapImage(new Uri($"pack://application:,,,/Pages/{imagePath}"));
                    return;
                }
            }
            catch { }
            PreviewImage.Source = new BitmapImage(new Uri("pack://application:,,,/Images/picture.png"));
        }

        private void SelectImageBtn_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dlg = new OpenFileDialog { Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
            if (dlg.ShowDialog() == true)
            {
                _selectedNewImagePath = dlg.FileName;
                LoadPreviewImage(_selectedNewImagePath);
            }
        }
        private string SaveResizedImage(string sourceFilePath)
        {
            string newFileName = $"{Guid.NewGuid()}.jpg";
            string destPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, newFileName);

            BitmapImage original = new BitmapImage();

            original.BeginInit();
            original.CacheOption = BitmapCacheOption.OnLoad;
            original.UriSource = new Uri(sourceFilePath);
            original.EndInit();

            TransformedBitmap resized = new TransformedBitmap(original, new ScaleTransform(300.0 / original.PixelWidth, 200.0 / original.PixelHeight));
            JpegBitmapEncoder encoder = new JpegBitmapEncoder();

            encoder.Frames.Add(BitmapFrame.Create(resized));
            using (FileStream fs = new FileStream(destPath, FileMode.Create))
            {
                encoder.Save(fs);
            }
            return destPath;
        }
        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ArticleTBox.Text) || TypeComboBox.SelectedItem == null || CategoryComboBox.SelectedItem == null || ManufacturerComboBox.SelectedItem == null || DealerComboBox.SelectedItem == null || string.IsNullOrWhiteSpace(UnitTBox.Text))
            {
                MessageBox.Show("Заполните все обязательные поля: артикул, наименование, категорию, производителя, поставщика и единицу измерения.", "Ошибка заполнения", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (!double.TryParse(PriceTBox.Text.Replace('.', ','), out double price) || price < 0)
            {
                MessageBox.Show("Стоимость товара не может быть отрицательной (допускаются сотые части).", "Ошибка цены", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (!double.TryParse(QuantityTBox.Text.Replace('.', ','), out double quantity) || quantity < 0)
            {
                MessageBox.Show("Количество товара на складе не может принимать отрицательные значения.", "Ошибка количества", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            if (!double.TryParse(DiscountTBox.Text.Replace('.', ','), out double discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть числом от 0 до 100.", "Ошибка скидки", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            try
            {
                if (_isNew)
                {
                    _currentProduct = new Products { ID = (Core.ContextHome.Products.Max(p => (double?)p.ID) ?? 0) + 1 };
                    Core.ContextHome.Products.Add(_currentProduct);
                }
                _currentProduct.Article = ArticleTBox.Text.Trim();
                _currentProduct.TypeID = ((ProductTypes)TypeComboBox.SelectedItem).ID;
                _currentProduct.CategoryID = ((Categories)CategoryComboBox.SelectedItem).ID;
                _currentProduct.ManufacturerID = ((Manufacturers)ManufacturerComboBox.SelectedItem).ID;
                _currentProduct.DealerID = ((Dealers)DealerComboBox.SelectedItem).ID;
                _currentProduct.Description = DescriptionTBox.Text?.Trim();
                _currentProduct.Price = Math.Round(price, 2);
                _currentProduct.Unit = UnitTBox.Text.Trim();
                _currentProduct.Discount = discount;

                if (!string.IsNullOrEmpty(_selectedNewImagePath))
                {
                    string oldImagePath = _currentProduct.Image;
                    _currentProduct.Image = SaveResizedImage(_selectedNewImagePath);
                    if (!_isNew && !string.IsNullOrWhiteSpace(oldImagePath) && File.Exists(oldImagePath))
                    {
                        PreviewImage.Source = null;
                        GC.Collect();
                        File.Delete(oldImagePath);
                    }
                }

                var invRecords = Core.ContextHome.Inventory.Where(i => i.ProductID == _currentProduct.ID).ToList();
                if (invRecords.Count == 0)
                {
                    Core.ContextHome.Inventory.Add(new Inventory { ID = (Core.ContextHome.Inventory.Max(i => (double?)i.ID) ?? 0) + 1, ProductID = _currentProduct.ID, Size = 40, Count = quantity });
                }
                else
                {
                    invRecords[0].Count = quantity;
                    for (int k = 1; k < invRecords.Count; k++) invRecords[k].Count = 0;
                }

                Core.ContextHome.SaveChanges();
                MessageBox.Show("Данные товара успешно сохранены.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                this.DialogResult = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении товара: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private void CancelBtn_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
        }
    }
}