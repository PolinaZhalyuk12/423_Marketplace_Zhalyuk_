
using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.ComponentModel;
using System.Globalization;
using System.Collections.Generic;

namespace _423_Marketplace_Zhalyuk.Pages
{
    public partial class ProductTabPage : Page
    {
        private List<Product> products;
        private ICollectionView productsView;

        public ProductTabPage()
        {
            InitializeComponent();

            if (!RoleSession.HasRole("Admin"))
                return;

            Loaded += (sender, args) =>
            {
                if (!RoleSession.HasRole("Admin"))
                {
                    MessageBox.Show(
                        "Этот раздел доступен только администратору.",
                        "Нет доступа",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    NavigationService?.Navigate(new AuthPage());
                }
            };

            IsVisibleChanged += Page_IsVisibleChanged;

            LoadData();
        }

        // Загрузка товаров
        private void LoadData()
        {
            using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
            {
                products = db.Product
                    .Include(p => p.User)
                    .Include(p => p.Category)
                    .ToList();
            }

            // Создание представления таблицы
            productsView = CollectionViewSource.GetDefaultView(products);

            DataGridProduct.ItemsSource = productsView;

            // Заполнение категорий
            var categories = products
                .Where(p => p.Category != null)
                .Select(p => p.Category.Name)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            categories.Insert(0, "Все категории");

            CategoryComboBox.ItemsSource = categories;
            CategoryComboBox.SelectedIndex = 0;

            // Заполнение продавцов
            var sellers = products
                .Where(p => p.User != null)
                .Select(p => p.User.FIO)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            sellers.Insert(0, "Все продавцы");

            SellerComboBox.ItemsSource = sellers;
            SellerComboBox.SelectedIndex = 0;

            ApplyFilters();
        }

        // Обновление при возвращении на страницу
        private void Page_IsVisibleChanged(
            object sender,
            DependencyPropertyChangedEventArgs e)
        {
            if (Visibility == Visibility.Visible)
                LoadData();
        }

        // Фильтрация
        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (productsView == null)
                return;

            string search = SearchBox.Text.Trim().ToLower();

            string category = CategoryComboBox.SelectedItem as string;
            string seller = SellerComboBox.SelectedItem as string;

            decimal minPrice;
            decimal maxPrice;

            bool hasMin = decimal.TryParse(
                MinPriceBox.Text,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out minPrice);

            bool hasMax = decimal.TryParse(
                MaxPriceBox.Text,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out maxPrice);

            productsView.Filter = item =>
            {
                Product p = item as Product;

                if (p == null)
                    return false;

                // Поиск по названию
                if (!string.IsNullOrEmpty(search))
                {
                    if (p.Name == null ||
                        !p.Name.ToLower().Contains(search))
                        return false;
                }

                // Фильтр категории
                if (!string.IsNullOrEmpty(category) &&
                    category != "Все категории")
                {
                    if (p.Category == null ||
                        p.Category.Name != category)
                        return false;
                }

                // Фильтр продавца
                if (!string.IsNullOrEmpty(seller) &&
                    seller != "Все продавцы")
                {
                    if (p.User == null ||
                        p.User.FIO != seller)
                        return false;
                }

                // Фильтр минимальной цены
                decimal price = Convert.ToDecimal(p.Price);

                if (hasMin && price < minPrice)
                    return false;

                // Фильтр максимальной цены
                if (hasMax && price > maxPrice)
                    return false;

                return true;
            };

            productsView.Refresh();
        }

        // Сортировка
        private void SortComboBox_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            if (productsView == null)
                return;

            ApplySort();
        }

        private void ApplySort()
        {
            productsView.SortDescriptions.Clear();

            var selected = SortComboBox.SelectedItem as ComboBoxItem;

            if (selected == null)
                return;

            string sort = selected.Tag.ToString();

            switch (sort)
            {
                case "NameAsc":
                    productsView.SortDescriptions.Add(
                        new SortDescription("Name",
                            ListSortDirection.Ascending));
                    break;

                case "NameDesc":
                    productsView.SortDescriptions.Add(
                        new SortDescription("Name",
                            ListSortDirection.Descending));
                    break;

                case "PriceAsc":
                    productsView.SortDescriptions.Add(
                        new SortDescription("Price",
                            ListSortDirection.Ascending));
                    break;

                case "PriceDesc":
                    productsView.SortDescriptions.Add(
                        new SortDescription("Price",
                            ListSortDirection.Descending));
                    break;

                case "QuantityAsc":
                    productsView.SortDescriptions.Add(
                        new SortDescription("Quantity",
                            ListSortDirection.Ascending));
                    break;

                case "QuantityDesc":
                    productsView.SortDescriptions.Add(
                        new SortDescription("Quantity",
                            ListSortDirection.Descending));
                    break;
            }

            productsView.Refresh();
        }

        // Добавление товара
        private void ButtonAdd_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AddProductPage(null));
        }

        // Редактирование товара
        private void ButtonEdit_Click(object sender, RoutedEventArgs e)
        {
            var product = (sender as Button)?.DataContext as Product;

            if (product == null)
                return;

            NavigationService?.Navigate(new AddProductPage(product));
        }

        // Удаление товаров
        private void ButtonDel_Click(object sender, RoutedEventArgs e)
        {
            var selected = DataGridProduct.SelectedItems
                .Cast<Product>()
                .ToList();

            if (selected.Count == 0)
            {
                MessageBox.Show("Выберите записи для удаления!");
                return;
            }

            if (MessageBox.Show(
                $"Удалить записей: {selected.Count}?",
                "Внимание",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
                {
                    foreach (var p in selected)
                    {
                        var entity = db.Product.Find(p.ID);

                        if (entity != null)
                            db.Product.Remove(entity);
                    }

                    db.SaveChanges();
                }

                MessageBox.Show("Данные успешно удалены!");

                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка удаления: " + ex.Message);
            }
        }
    }
}
