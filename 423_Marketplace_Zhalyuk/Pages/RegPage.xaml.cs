using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace _423_Marketplace_Zhalyuk.Pages
{
    public partial class RegPage : Page
    {
        public RegPage()
        {
            InitializeComponent();
        }

        public static string GetHash(string password)
        {
            using (var hash = SHA1.Create())
            {
                return string.Concat(hash
                    .ComputeHash(Encoding.UTF8.GetBytes(password))
                    .Select(x => x.ToString("X2")));
            }
        }

        private void txtbxLog_TextChanged(object sender, TextChangedEventArgs e)
        {
            lblLogHint.Visibility = string.IsNullOrEmpty(txtbxLog.Text)
                ? Visibility.Visible : Visibility.Hidden;
        }

        private void passBxFrst_PasswordChanged(object sender, RoutedEventArgs e)
        {
            lblPassHint.Visibility = string.IsNullOrEmpty(passBxFrst.Password)
                ? Visibility.Visible : Visibility.Hidden;
        }

        private void passBxScnd_PasswordChanged(object sender, RoutedEventArgs e)
        {
            lblPassSecHint.Visibility = string.IsNullOrEmpty(passBxScnd.Password)
                ? Visibility.Visible : Visibility.Hidden;
        }

        private void txtbxFIO_TextChanged(object sender, TextChangedEventArgs e)
        {
            lblFioHint.Visibility = string.IsNullOrEmpty(txtbxFIO.Text)
                ? Visibility.Visible : Visibility.Hidden;
        }

        private void lblLogHint_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            txtbxLog.Focus();
        }

        private void lblPassHint_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            passBxFrst.Focus();
        }

        private void lblPassSecHint_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            passBxScnd.Focus();
        }

        private void lblFioHint_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            txtbxFIO.Focus();
        }

        private void regButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(txtbxLog.Text) ||
                string.IsNullOrEmpty(txtbxFIO.Text) ||
                string.IsNullOrEmpty(passBxFrst.Password) ||
                string.IsNullOrEmpty(passBxScnd.Password))
            {
                MessageBox.Show("Заполните все поля!", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
            {
                var existingUser = db.User
                    .AsNoTracking()
                    .FirstOrDefault(u => u.Login == txtbxLog.Text);

                if (existingUser != null)
                {
                    MessageBox.Show("Пользователь с таким логином уже существует!",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string password = passBxFrst.Password;
                bool hasLetter = password.Any(c => (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'));
                bool hasDigit = password.Any(c => c >= '0' && c <= '9');
                bool validCharacters = password.All(c =>
                    (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'));

                if (password.Length != 8 || !validCharacters || !hasLetter || !hasDigit)
                {
                    MessageBox.Show("Пароль должен содержать ровно 8 символов: английские буквы и цифры. Используйте хотя бы одну букву и одну цифру.",
                        "Требования к паролю", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (passBxFrst.Password != passBxScnd.Password)
                {
                    MessageBox.Show("Пароли не совпадают!",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Роль выбирается пользователем в форме регистрации.
                var selectedRole = RoleComboBox.SelectedItem as ComboBoxItem;
                string roleName = selectedRole == null ? "Buyer" : selectedRole.Tag.ToString();
                var role = db.Role.AsNoTracking().FirstOrDefault(r => r.Name == roleName);

                if (role == null)
                {
                    MessageBox.Show("Не удалось найти роль в базе данных!",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var newUser = new User
                {
                    Login = txtbxLog.Text,
                    Password = GetHash(passBxFrst.Password),
                    RoleID = role.ID,
                    FIO = txtbxFIO.Text,
                    CreatedAt = DateTime.Now
                };

                db.User.Add(newUser);
                db.SaveChanges();

                MessageBox.Show("Пользователь успешно зарегистрирован! Ваша роль: " + role.Name,
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                txtbxLog.Clear();
                passBxFrst.Clear();
                passBxScnd.Clear();
                txtbxFIO.Clear();
    
                NavigationService?.Navigate(new AuthPage());
            }
        }
    }
}