using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Data.Entity;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace _423_Marketplace_Zhalyuk.Pages
{
    public partial class StorePage : Page
    {
        private List<Product> _allProducts = new List<Product>();

        private string _selectedCategory = "Все товары";

        public StorePage()
        {
            InitializeComponent();

            Loaded += (sender, args) =>
            {
                if (!RoleSession.HasRole("Buyer"))
                {
                    MessageBox.Show(
                        "Каталог доступен только покупателям.",
                        "Нет доступа",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    NavigationService?.Navigate(new AuthPage());
                    return;
                }

                LoadProducts();
                LoadCategories();
            };
        }

        // Загрузка товаров из базы данных
        private void LoadProducts()
        {
            try
            {
                using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
                {
                    _allProducts = db.Product
                        .Include(p => p.Category)
                        .Where(p => p.Quantity > 0)
                        .OrderBy(p => p.Name)
                        .ToList();
                }

                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить каталог.\n\n" + ex.Message,
                    "Ошибка подключения",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Загрузка категорий
        private void LoadCategories()
        {
            var names = new List<string>
            {
                "Все товары"
            };

            names.AddRange(
                _allProducts
                    .Where(p => p.Category != null)
                    .Select(p => p.Category.Name)
                    .Distinct()
                    .OrderBy(x => x)
            );

            CategoryPanel.Children.Clear();

            foreach (string name in names)
            {
                var button = new Button
                {
                    Content = name,
                    MinWidth = 105,
                    Height = 34,
                    Margin = new Thickness(0, 0, 8, 8),
                    Padding = new Thickness(13, 4, 13, 4),
                    Tag = name,

                    Background = name == _selectedCategory
                        ? Brushes.PaleVioletRed
                        : (Brush)Application.Current.Resources["SoftPinkBrush"],

                    Foreground = name == _selectedCategory
                        ? Brushes.White
                        : (Brush)Application.Current.Resources["ForegroundBrush"]
                };

                button.Click += CategoryButton_Click;

                CategoryPanel.Children.Add(button);
            }
        }

        // Выбор категории
        private void CategoryButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;

            if (button == null)
                return;

            _selectedCategory = button.Tag.ToString();

            LoadCategories();
            ApplyFilters();
        }

        // Поиск по названию и описанию
        private void SearchBox_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        // Фильтрация по цене
        private void PriceFilter_TextChanged(
            object sender,
            TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        // Изменение сортировки
        private void SortComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (IsLoaded)
                ApplyFilters();
        }

        // Фильтрация и сортировка
        private void ApplyFilters()
        {
            if (ProductsItems == null)
                return;

            IEnumerable<Product> query = _allProducts;

            // Фильтр по категории
            if (_selectedCategory != "Все товары")
            {
                query = query.Where(p =>
                    p.Category != null &&
                    p.Category.Name == _selectedCategory);
            }

            // Поиск
            string search = SearchBox.Text.Trim().ToLowerInvariant();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    (p.Name ?? "").ToLowerInvariant().Contains(search) ||
                    (p.Description ?? "").ToLowerInvariant().Contains(search));
            }

            // Минимальная цена
            decimal minPrice;

            bool hasMin = decimal.TryParse(
                MinPriceBox.Text,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out minPrice);

            // Максимальная цена
            decimal maxPrice;

            bool hasMax = decimal.TryParse(
                MaxPriceBox.Text,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out maxPrice);

            if (hasMin)
            {
                query = query.Where(p =>
                    Convert.ToDecimal(p.Price) >= minPrice);
            }

            if (hasMax)
            {
                query = query.Where(p =>
                    Convert.ToDecimal(p.Price) <= maxPrice);
            }

            // Сортировка
            string sortMode =
                (SortComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString()
                ?? "NameAsc";

            switch (sortMode)
            {
                case "NameDesc":
                    query = query.OrderByDescending(p => p.Name);
                    break;

                case "PriceAsc":
                    query = query.OrderBy(p => p.Price)
                                 .ThenBy(p => p.Name);
                    break;

                case "PriceDesc":
                    query = query.OrderByDescending(p => p.Price)
                                 .ThenBy(p => p.Name);
                    break;

                case "QuantityAsc":
                    query = query.OrderBy(p => p.Quantity);
                    break;

                case "QuantityDesc":
                    query = query.OrderByDescending(p => p.Quantity);
                    break;

                default:
                    query = query.OrderBy(p => p.Name);
                    break;
            }

            // Вывод товаров
            var result = query.ToList();

            ProductsItems.ItemsSource = result;

            ResultCountText.Text =
                "Найдено товаров: " + result.Count;

            EmptyText.Visibility = result.Count == 0
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        // Сброс фильтров
        private void ResetFilters_Click(
            object sender,
            RoutedEventArgs e)
        {
            SearchBox.Clear();
            MinPriceBox.Clear();
            MaxPriceBox.Clear();

            _selectedCategory = "Все товары";

            SortComboBox.SelectedIndex = 0;

            LoadCategories();
            ApplyFilters();
        }

        // Добавление товара в корзину
        private void AddToCart_Click(
            object sender,
            RoutedEventArgs e)
        {
            Button button = sender as Button;

            if (button == null)
                return;

            int productId = (int)button.Tag;

            try
            {
                using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
                {
                    var product = db.Product
                        .FirstOrDefault(p => p.ID == productId);

                    if (product == null)
                    {
                        MessageBox.Show("Товар не найден.");
                        return;
                    }

                    if (product.Quantity <= 0)
                    {
                        MessageBox.Show("Товара нет в наличии.");
                        return;
                    }

                    int currentQuantity =
                        CartService.GetQuantity(productId);

                    if (currentQuantity >= product.Quantity)
                    {
                        MessageBox.Show(
                            "Больше товаров нет в наличии.");

                        return;
                    }

                    CartService.Add(
                        productId,
                        product.Quantity);
                }

                MessageBox.Show(
                    "Товар добавлен в корзину.",
                    "Pink Dream Market",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось добавить товар:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Переход в корзину
        private void CartButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            NavigationService?.Navigate(new CartPage());
        }
    }
}