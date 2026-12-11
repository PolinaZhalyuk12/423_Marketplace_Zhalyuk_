using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.IO;
using Microsoft.Win32; 

namespace _423_Marketplace_Zhalyuk.Pages
{
    public partial class AddUserPage : Page
    {
        private User _currentUser = new User();
        private string _selectedPhotoPath = "";

        public AddUserPage(User selectedUser)
        {
            InitializeComponent();
            if (!RoleSession.HasRole("Admin")) return;
            Loaded += (sender, args) =>
            {
                if (!RoleSession.HasRole("Admin"))
                {
                    MessageBox.Show("Этот раздел доступен только администратору.", "Нет доступа", MessageBoxButton.OK, MessageBoxImage.Warning);
                    NavigationService?.Navigate(new AuthPage());
                }
            };

            if (selectedUser != null)
                _currentUser = selectedUser;

            using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
            {
                cmbRole.ItemsSource = db.Role.ToList();
            }

            DataContext = _currentUser;

            if (!string.IsNullOrEmpty(_currentUser.Photo))
            {
                _selectedPhotoPath = _currentUser.Photo;
                try
                {
                    PhotoPreview.Source = new BitmapImage(new Uri(_currentUser.Photo, UriKind.RelativeOrAbsolute));
                }
                catch { /* Если файл не найден, оставляем стандартную */ }
            }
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

        private void SelectPhoto_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "Выберите фотографию";
            openFileDialog.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";

            if (openFileDialog.ShowDialog() == true)
            {
                _selectedPhotoPath = openFileDialog.FileName;

                BitmapImage bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(_selectedPhotoPath, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();

                PhotoPreview.Source = bitmap;
            }
        }

        private void RemovePhoto_Click(object sender, RoutedEventArgs e)
        {
            _selectedPhotoPath = "";
            PhotoPreview.Source = new BitmapImage(new Uri("/res/default.png", UriKind.Relative));
        }

        private void ButtonSave_Click(object sender, RoutedEventArgs e)
        {
            var errors = new StringBuilder();

            if (string.IsNullOrWhiteSpace(_currentUser.Login))
                errors.AppendLine("Укажите логин!");
            if (string.IsNullOrWhiteSpace(_currentUser.FIO))
                errors.AppendLine("Укажите ФИО!");
            if (cmbRole.SelectedItem == null)
                errors.AppendLine("Выберите роль!");

            if (errors.Length > 0)
            {
                MessageBox.Show(errors.ToString());
                return;
            }

            _currentUser.RoleID = ((Role)cmbRole.SelectedItem).ID;
            _currentUser.Role = null;

            if (!string.IsNullOrWhiteSpace(TBPass.Text) && TBPass.Text.Length >= 6)
            {
                _currentUser.Password = GetHash(TBPass.Text);
            }

            if (!string.IsNullOrEmpty(_selectedPhotoPath) && File.Exists(_selectedPhotoPath))
            {
                string imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
                if (!Directory.Exists(imagesFolder))
                    Directory.CreateDirectory(imagesFolder);

                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(_selectedPhotoPath);
                string destPath = Path.Combine(imagesFolder, fileName);

                if (_selectedPhotoPath != destPath)
                    File.Copy(_selectedPhotoPath, destPath, true);

                _currentUser.Photo = "/Images/" + fileName;
            }
            else
            {
                _currentUser.Photo = null; 
            }

            try
            {
                using (var db = new DB_Marketplace_ZhalyukPolinaEntities1())
                {
                    if (_currentUser.ID == 0)
                    {
                        _currentUser.CreatedAt = DateTime.Now;
                        db.User.Add(_currentUser);
                    }
                    else
                    {
                        db.Entry(_currentUser).State = System.Data.Entity.EntityState.Modified;
                    }
                    db.SaveChanges();
                }
                MessageBox.Show("Данные успешно сохранены!");
                NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void ButtonClean_Click(object sender, RoutedEventArgs e)
        {
            TBLogin.Text = "";
            TBPass.Text = "";
            TBFio.Text = "";
            TBEmail.Text = "";
            TBPhoto.Text = "";
            cmbRole.SelectedItem = null;
            _selectedPhotoPath = "";
            PhotoPreview.Source = new BitmapImage(new Uri("/res/default.png", UriKind.Relative));
        }
    }
}