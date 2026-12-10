
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace _423_Marketplace_Zhalyuk.Pages
{
    public partial class AddProductPage : Page
    {
        private Product _currentProduct = new Product();

        private readonly bool _sellerMode;

        private string _selectedPhotoPath;

        // Стандартная фотография
        private const string DefaultPhoto = "/res/images/default.png";

        public AddProductPage(Product selectedProduct)
            : this(selectedProduct, false)
        {
        }

        public AddProductPage(Product selectedProduct, bool sellerMode)
        {
            InitializeComponent();

            _sellerMode = sellerMode;

            bool allowed = _sellerMode
                ? RoleSession.HasRole("Seller")
                : RoleSession.HasRole("Admin");

            if (!allowed)
            {
                Loaded += (sender, args) =>
                {
                    MessageBox.Show(
                        "Нет прав для управления товарами.",
                        "Нет доступа",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    NavigationService?.Navigate(new AuthPage());
                };

                return;
            }

            // Продавец не может выбирать другого продавца
            if (_sellerMode)
            {
                CBUser.Visibility = Visibility.Collapsed;

                var grid = CBUser.Parent as Grid;

                if (grid != null)
                {
                    var label = grid.Children
                        .OfType<TextBlock>()
                        .FirstOrDefault(t => Grid.GetRow(t) == 4);

                    if (label != null)
                        label.Visibility = Visibility.Collapsed;
                }
            }

            // Загружаем категории и продавцов
            using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
            {
                CBCategory.ItemsSource = db.Category.ToList();

                CBUser.ItemsSource = _sellerMode
                    ? db.User.Where(u => u.ID == RoleSession.UserId.Value).ToList()
                    : db.User.Where(u => u.Role.Name == "Seller").ToList();
            }

            if (selectedProduct != null)
            {
                // Проверяем владельца товара
                if (_sellerMode &&
                    selectedProduct.SellerID != RoleSession.UserId)
                {
                    MessageBox.Show(
                        "Нельзя редактировать чужой товар.",
                        "Нет доступа",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    NavigationService?.GoBack();
                    return;
                }

                _currentProduct = selectedProduct;

                CBCategory.SelectedItem = CBCategory.Items
                    .Cast<Category>()
                    .FirstOrDefault(c => c.ID == _currentProduct.CategoryID);

                CBUser.SelectedItem = CBUser.Items
                    .Cast<User>()
                    .FirstOrDefault(u => u.ID == _currentProduct.SellerID);

                // Показываем фотографию товара
                if (!string.IsNullOrWhiteSpace(_currentProduct.Photo))
                {
                    _selectedPhotoPath = _currentProduct.Photo;
                    ShowPhoto(_selectedPhotoPath);
                }
                else
                {
                    SetDefaultPhoto();
                }
            }
            else
            {
                // Для нового товара автоматически ставим картинку
                SetDefaultPhoto();
            }

            DataContext = _currentProduct;
        }

        // ==========================================
        // СТАНДАРТНАЯ ФОТОГРАФИЯ
        // ==========================================

        private void SetDefaultPhoto()
        {
            _selectedPhotoPath = DefaultPhoto;

            ShowPhoto(DefaultPhoto);

            PhotoInfo.Text = "Стандартная фотография товара";
        }

        // ==========================================
        // ВЫБОР ФОТОГРАФИИ
        // ==========================================

        private void ChoosePhoto_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();

            dialog.Title = "Выберите фотографию товара";

            dialog.Filter =
                "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                string imagesFolder = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "res",
                    "images");

                Directory.CreateDirectory(imagesFolder);

                // Создаём уникальное имя файла
                string extension = Path.GetExtension(dialog.FileName);

                string fileName = Guid.NewGuid().ToString("N") + extension;

                string destination = Path.Combine(imagesFolder, fileName);

                File.Copy(dialog.FileName, destination, true);

                _selectedPhotoPath = destination;

                ShowPhoto(destination);

                PhotoInfo.Text = "Выбрано: " +
                    Path.GetFileName(dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить фотографию:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ==========================================
        // ПРЕДВАРИТЕЛЬНЫЙ ПРОСМОТР
        // ==========================================

        private void ShowPhoto(string path)
        {
            try
            {
                BitmapImage image = new BitmapImage();

                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;

                // Если путь начинается с /, используем ресурс WPF
                if (path.StartsWith("/"))
                {
                    image.UriSource = new Uri(
                        "pack://application:,,," + path,
                        UriKind.Absolute);
                }
                else
                {
                    image.UriSource = new Uri(
                        Path.GetFullPath(path),
                        UriKind.Absolute);
                }

                image.EndInit();

                ImagePreview.Source = image;
            }
            catch (Exception)
            {
                ImagePreview.Source = null;

                PhotoInfo.Text = "Не удалось загрузить фотографию.";
            }
        }

        // ==========================================
        // УБРАТЬ ФОТОГРАФИЮ
        // ==========================================

        private void RemovePhoto_Click(object sender, RoutedEventArgs e)
        {
            _selectedPhotoPath = null;

            ImagePreview.Source = null;

            PhotoInfo.Text = "Фотография не выбрана";
        }

        // ==========================================
        // СОХРАНЕНИЕ
        // ==========================================

        private void ButtonSave_Click(object sender, RoutedEventArgs e)
        {
            // Обновляем значения из текстовых полей
            TBName.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            TBPrice.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
            TBQuantity.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();

            var errors = new StringBuilder();

            if (string.IsNullOrWhiteSpace(_currentProduct.Name))
                errors.AppendLine("Укажите название!");

            if (CBCategory.SelectedItem == null)
                errors.AppendLine("Выберите категорию!");

            if (!_sellerMode && CBUser.SelectedItem == null)
                errors.AppendLine("Выберите продавца!");

            if (errors.Length > 0)
            {
                MessageBox.Show(errors.ToString());
                return;
            }

            _currentProduct.CategoryID =
                ((Category)CBCategory.SelectedItem).ID;

            if (_sellerMode)
            {
                _currentProduct.SellerID = RoleSession.UserId.Value;
            }
            else
            {
                _currentProduct.SellerID =
                    ((User)CBUser.SelectedItem).ID;
            }

            // Сохраняем путь к фотографии
            _currentProduct.Photo = _selectedPhotoPath;

            try
            {
                using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
                {
                    if (_currentProduct.ID == 0)
                    {
                        _currentProduct.CreatedAt = DateTime.Now;

                        db.Product.Add(_currentProduct);
                    }
                    else
                    {
                        var existing = db.Product.FirstOrDefault(
                            p => p.ID == _currentProduct.ID);

                        if (existing == null ||
                            (_sellerMode &&
                             existing.SellerID != RoleSession.UserId.Value))
                        {
                            MessageBox.Show(
                                "Товар не найден или у вас нет прав на его изменение.",
                                "Нет доступа",
                                MessageBoxButton.OK,
                                MessageBoxImage.Warning);

                            return;
                        }

                        existing.Name = _currentProduct.Name;
                        existing.Description = _currentProduct.Description;
                        existing.Price = _currentProduct.Price;
                        existing.Quantity = _currentProduct.Quantity;
                        existing.CategoryID = _currentProduct.CategoryID;

                        existing.Photo = _currentProduct.Photo;

                        if (!_sellerMode)
                            existing.SellerID = _currentProduct.SellerID;
                    }

                    db.SaveChanges();
                }

                MessageBox.Show(
                    "Данные успешно сохранены!",
                    "Pink Dream Market",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось сохранить товар:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // ==========================================
        // ОЧИСТКА
        // ==========================================

        private void ButtonClean_Click(object sender, RoutedEventArgs e)
        {
            TBName.Text = "";
            TBPrice.Text = "";
            TBQuantity.Text = "";

            CBCategory.SelectedItem = null;
            CBUser.SelectedItem = null;

            // Возвращаем стандартную фотографию
            SetDefaultPhoto();
        }
    }
}
