using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace _423_Marketplace_Zhalyuk.Pages
{
    public partial class CartPage : Page
    {
        private List<CartRow> _rows = new List<CartRow>();

        private class CartRow
        {
            public int ID { get; set; }
            public string Name { get; set; }
            public decimal Price { get; set; }
            public int CartQuantity { get; set; }
            public int Stock { get; set; }

            public decimal LineTotal
            {
                get { return Price * CartQuantity; }
            }
        }

        public CartPage()
        {
            InitializeComponent();

            Loaded += (s, e) =>
            {
                if (!RoleSession.HasRole("Buyer"))
                {
                    MessageBox.Show("Корзина доступна только покупателям.");
                    NavigationService?.Navigate(new AuthPage());
                    return;
                }

                LoadCart();
            };
        }

        private void LoadCart()
        {
            try
            {
                using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
                {
                    var ids = CartService.Items.Keys.ToList();

                    var products = db.Product
                        .Where(p => ids.Contains(p.ID))
                        .ToList();

                    _rows = products.Select(p => new CartRow
                    {
                        ID = p.ID,
                        Name = p.Name,
                        Price = p.Price,
                        CartQuantity = CartService.GetQuantity(p.ID),
                        Stock = p.Quantity
                    }).ToList();
                }

                CartGrid.ItemsSource = null;
                CartGrid.ItemsSource = _rows;

                decimal total = _rows.Sum(x => x.LineTotal);
                TotalText.Text = total.ToString("N2") + " ₽";

                EmptyText.Visibility = _rows.Count == 0
                    ? Visibility.Visible
                    : Visibility.Collapsed;

                CartGrid.Visibility = _rows.Count == 0
                    ? Visibility.Collapsed
                    : Visibility.Visible;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить корзину: " + ex.Message);
            }
        }

        private CartRow SelectedRow
        {
            get { return CartGrid.SelectedItem as CartRow; }
        }

        private void Decrease_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedRow == null)
            {
                MessageBox.Show("Сначала выберите товар.");
                return;
            }

            CartService.SetQuantity(
                SelectedRow.ID,
                SelectedRow.CartQuantity - 1);

            LoadCart();
        }

        private void Increase_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedRow == null)
            {
                MessageBox.Show("Сначала выберите товар.");
                return;
            }

            if (SelectedRow.CartQuantity >= SelectedRow.Stock)
            {
                MessageBox.Show("Больше товаров нет в наличии.");
                return;
            }

            CartService.SetQuantity(
                SelectedRow.ID,
                SelectedRow.CartQuantity + 1);

            LoadCart();
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            if (SelectedRow == null)
            {
                MessageBox.Show("Сначала выберите товар.");
                return;
            }

            CartService.Remove(SelectedRow.ID);
            LoadCart();
        }

        private void Checkout_Click(object sender, RoutedEventArgs e)
        {
            if (!RoleSession.UserId.HasValue ||
                !RoleSession.HasRole("Buyer"))
            {
                MessageBox.Show("Войдите под аккаунтом покупателя.");
                return;
            }

            if (CartService.Items.Count == 0)
            {
                MessageBox.Show("Корзина пуста.");
                return;
            }

            if (string.IsNullOrWhiteSpace(AddressBox.Text))
            {
                MessageBox.Show("Укажите адрес доставки.");
                AddressBox.Focus();
                return;
            }

            try
            {
                using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
                using (var transaction = db.Database.BeginTransaction())
                {
                    var ids = CartService.Items.Keys.ToList();

                    var products = db.Product
                        .Where(p => ids.Contains(p.ID))
                        .ToList();

                    foreach (var pair in CartService.Items)
                    {
                        var product = products.FirstOrDefault(
                            p => p.ID == pair.Key);

                        if (product == null || product.Quantity < pair.Value)
                        {
                            MessageBox.Show(
                                "Один из товаров больше не доступен в нужном количестве.");

                            transaction.Rollback();
                            LoadCart();
                            return;
                        }
                    }

                    var status = db.OrderStatus
                        .FirstOrDefault(s => s.Name == "Новый")
                        ?? db.OrderStatus
                            .OrderBy(s => s.ID)
                            .FirstOrDefault();

                    if (status == null)
                    {
                        MessageBox.Show("В базе данных нет статусов заказов.");
                        transaction.Rollback();
                        return;
                    }

                    decimal total = 0;

                    foreach (var pair in CartService.Items)
                    {
                        var product = products.First(p => p.ID == pair.Key);
                        total += product.Price * pair.Value;
                    }

                    var order = new Order
                    {
                        UserID = RoleSession.UserId.Value,
                        Date = DateTime.Now,
                        StatusID = status.ID,
                        TotalAmount = total,
                        DeliveryAddress = AddressBox.Text.Trim()
                    };

                    db.Order.Add(order);
                    db.SaveChanges();

                    foreach (var pair in CartService.Items)
                    {
                        var product = products.First(p => p.ID == pair.Key);

                        db.OrderItem.Add(new OrderItem
                        {
                            OrderID = order.ID,
                            ProductID = product.ID,
                            Quantity = pair.Value,
                            PriceAtPurchase = product.Price
                        });

                        product.Quantity -= pair.Value;
                    }

                    db.SaveChanges();
                    transaction.Commit();
                }

                CartService.Clear();

                MessageBox.Show(
                    "Заказ успешно оформлен!",
                    "Pink Dream Market",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                LoadCart();
                NavigationService?.Navigate(new StorePage());
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось оформить заказ:\n" + ex.Message,
                    "Ошибка оформления",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void BackToStore_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new StorePage());
        }
    }
}