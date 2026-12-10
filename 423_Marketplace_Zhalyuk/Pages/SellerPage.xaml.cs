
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
    public partial class SellerPage : Page
    {
        private List<Product> products;
        private ICollectionView productsView;

        private List<OrderStatus> orderStatuses;

        public SellerPage()
        {
            InitializeComponent();

            Loaded += (sender, args) =>
            {
                if (!RoleSession.HasRole("Seller"))
                {
                    MessageBox.Show(
                        "Доступ разрешён только продавцам.",
                        "Нет доступа",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    NavigationService?.Navigate(new AuthPage());
                    return;
                }

                WelcomeText.Text = "Здравствуйте, " +
                    RoleSession.UserName +
                    "! Здесь отображаются ваши товары и заказы.";

                LoadProducts();
                LoadOrders();
            };
        }

        // ==========================================
        // МОИ ТОВАРЫ
        // ==========================================

        private void LoadProducts()
        {
            if (!RoleSession.UserId.HasValue)
                return;

            using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
            {
                products = db.Product
                    .Include(p => p.Category)
                    .Where(p => p.SellerID == RoleSession.UserId.Value)
                    .OrderBy(p => p.Name)
                    .ToList();
            }

            productsView = CollectionViewSource.GetDefaultView(products);
            ProductsGrid.ItemsSource = productsView;

            var categories = products
                .Where(p => p.Category != null)
                .Select(p => p.Category.Name)
                .Distinct()
                .OrderBy(x => x)
                .ToList();

            categories.Insert(0, "Все категории");

            CategoryComboBox.ItemsSource = categories;
            CategoryComboBox.SelectedIndex = 0;

            ApplyFilters();
            ApplySort();
        }

        private void SearchBox_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void PriceFilter_TextChanged(
            object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void CategoryComboBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            if (productsView == null)
                return;

            string search = SearchBox.Text.Trim().ToLowerInvariant();

            string category = CategoryComboBox.SelectedItem as string;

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

                if (!string.IsNullOrEmpty(search))
                {
                    if (p.Name == null ||
                        !p.Name.ToLowerInvariant().Contains(search))
                        return false;
                }

                if (!string.IsNullOrEmpty(category) &&
                    category != "Все категории")
                {
                    if (p.Category == null ||
                        p.Category.Name != category)
                        return false;
                }

                decimal price = Convert.ToDecimal(p.Price);

                if (hasMin && price < minPrice)
                    return false;

                if (hasMax && price > maxPrice)
                    return false;

                return true;
            };

            productsView.Refresh();
        }

        private void SortComboBox_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            ApplySort();
        }

        private void ApplySort()
        {
            if (productsView == null)
                return;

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

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AddProductPage(null, true));
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            var product = (sender as Button)?.DataContext as Product;

            if (product == null ||
                product.SellerID != RoleSession.UserId)
                return;

            NavigationService?.Navigate(new AddProductPage(product, true));
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            var selected = ProductsGrid.SelectedItems
                .Cast<Product>()
                .ToList();

            if (selected.Count == 0)
            {
                MessageBox.Show("Сначала выберите товар.");
                return;
            }

            if (MessageBox.Show(
                "Удалить выбранные товары: " + selected.Count + "?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
                {
                    foreach (var product in selected)
                    {
                        var entity = db.Product.FirstOrDefault(
                            p => p.ID == product.ID &&
                                 p.SellerID == RoleSession.UserId.Value);

                        if (entity != null)
                            db.Product.Remove(entity);
                    }

                    db.SaveChanges();
                }

                LoadProducts();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось удалить товар: " + ex.Message);
            }
        }

        // ==========================================
        // МОИ ЗАКАЗЫ
        // ==========================================

        // Вспомогательный класс для отображения строк заказов
        public class SellerOrderRow
        {
            public int OrderID { get; set; }
            public DateTime OrderDate { get; set; }
            public string BuyerName { get; set; }
            public string ProductName { get; set; }
            public int Quantity { get; set; }
            public decimal PriceAtPurchase { get; set; }
            public decimal LineTotal { get; set; }
            public string StatusName { get; set; }
            public int StatusID { get; set; }
        }

        private void LoadOrders()
        {
            if (!RoleSession.UserId.HasValue)
                return;

            try
            {
                using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
                {
                    // Загружаем существующие статусы
                    orderStatuses = db.OrderStatus
                        .OrderBy(s => s.ID)
                        .ToList();

                    StatusComboBox.ItemsSource = orderStatuses;

                    // Получаем только позиции товаров текущего продавца
                    var result =
                        (from order in db.Order
                         join item in db.OrderItem
                             on order.ID equals item.OrderID
                         join product in db.Product
                             on item.ProductID equals product.ID
                         join buyer in db.User
                             on order.UserID equals buyer.ID
                         join status in db.OrderStatus
                             on order.StatusID equals status.ID
                         where product.SellerID == RoleSession.UserId.Value
                         orderby order.Date descending
                         select new SellerOrderRow
                         {
                             OrderID = order.ID,
                             OrderDate = order.Date,
                             BuyerName = buyer.FIO,
                             ProductName = product.Name,
                             Quantity = item.Quantity,
                             PriceAtPurchase = item.PriceAtPurchase,
                             LineTotal = item.Quantity * item.PriceAtPurchase,
                             StatusName = status.Name,
                             StatusID = status.ID
                         }).ToList();

                    OrdersGrid.ItemsSource = result;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось загрузить заказы:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // При выборе заказа подставляем его текущий статус
        private void OrdersGrid_SelectionChanged(
            object sender, SelectionChangedEventArgs e)
        {
            var selected = OrdersGrid.SelectedItem as SellerOrderRow;

            if (selected == null || orderStatuses == null)
                return;

            StatusComboBox.SelectedItem = orderStatuses
                .FirstOrDefault(s => s.ID == selected.StatusID);
        }

        // Изменение статуса
        private void ChangeStatus_Click(object sender, RoutedEventArgs e)
        {
            var selected = OrdersGrid.SelectedItem as SellerOrderRow;

            if (selected == null)
            {
                MessageBox.Show(
                    "Сначала выберите заказ.",
                    "Заказы",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            var newStatus = StatusComboBox.SelectedItem as OrderStatus;

            if (newStatus == null)
            {
                MessageBox.Show("Выберите новый статус.");
                return;
            }

            if (MessageBox.Show(
                "Изменить статус заказа №" + selected.OrderID +
                " на «" + newStatus.Name + "»?",
                "Изменение статуса",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
                {
                    var order = db.Order.FirstOrDefault(
                        o => o.ID == selected.OrderID);

                    if (order == null)
                    {
                        MessageBox.Show("Заказ не найден.");
                        return;
                    }

                    order.StatusID = newStatus.ID;

                    db.SaveChanges();
                }

                MessageBox.Show(
                    "Статус заказа успешно изменён!",
                    "Pink Dream Market",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoadOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось изменить статус:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void RefreshOrders_Click(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        // ==========================================
        // ВЫХОД
        // ==========================================

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            RoleSession.SignOut();
            NavigationService?.Navigate(new AuthPage());
        }
    }
}
