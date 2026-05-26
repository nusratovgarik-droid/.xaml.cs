using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace СтройМатериалы
{
    // ===== МОДЕЛИ (всё в одном файле) =====
    public class User
    {
        [Key] public int Id { get; set; }
        public string Login { get; set; }
        public string Password { get; set; }
        public int RoleId { get; set; }
    }

    public class StuffRole
    {
        [Key] public int Id { get; set; }
        public string Type { get; set; }
    }

    public class CategoryTovar
    {
        [Key] public int Id { get; set; }
        public string Type { get; set; }
    }

    public class Tovar
    {
        [Key] public int Id { get; set; }
        public string Articul { get; set; }
        public string Name { get; set; }
        public decimal? Cena { get; set; }
        public int KolSklade { get; set; }
        public int CategoryTovarId { get; set; }
    }

    // Контекст БД
    public class MyDbContext : DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<StuffRole> StuffRoles { get; set; }
        public DbSet<CategoryTovar> CategoryTovars { get; set; }
        public DbSet<Tovar> Tovars { get; set; }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            // 🔥 ЗАМЕНИТЕ НА ВАШУ СТРОКУ ПОДКЛЮЧЕНИЯ
            optionsBuilder.UseSqlServer(@"Server=localhost;Database=ИмяВашейБД;Trusted_Connection=True;TrustServerCertificate=True;");
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<User>().ToTable("User");
            modelBuilder.Entity<StuffRole>().ToTable("StuffRole");
            modelBuilder.Entity<CategoryTovar>().ToTable("CategoryTovar");
            modelBuilder.Entity<Tovar>().ToTable("Tovar");
        }
    }

    // ===== ГЛАВНОЕ ОКНО =====
    public partial class MainWindow : Window
    {
        private string _currentRole = "guest";
        private MyDbContext _db;

        public MainWindow()
        {
            InitializeComponent();
            _db = new MyDbContext();
            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                var query = _db.Tovars.Select(p => new { p.Id, p.Name, p.Cena, p.KolSklade });
                
                // Фильтры для авторизованных
                if (_currentRole != "guest")
                {
                    string search = txtSearch.Text.Trim();
                    if (!string.IsNullOrEmpty(search))
                        query = query.Where(p => p.Name.Contains(search));
                    
                    string sort = (cmbSort.SelectedItem as ComboBoxItem)?.Content.ToString();
                    if (sort == "Цена ↑") query = query.OrderBy(p => p.Cena);
                    else if (sort == "Цена ↓") query = query.OrderByDescending(p => p.Cena);
                }
                
                dgProducts.ItemsSource = query.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void ApplyFilter(object sender, RoutedEventArgs e) => LoadProducts();

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            // Простой диалог входа
            var loginDialog = new Window
            {
                Title = "Вход",
                Width = 300,
                Height = 200,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                Content = new StackPanel
                {
                    Margin = new Thickness(10),
                    Children =
                    {
                        new TextBlock { Text = "Логин:", Margin = new Thickness(0,0,0,5) },
                        new TextBox { Name = "txtLogin", Margin = new Thickness(0,0,0,10) },
                        new TextBlock { Text = "Пароль:", Margin = new Thickness(0,0,0,5) },
                        new PasswordBox { Name = "txtPassword", Margin = new Thickness(0,0,0,15) },
                        new Button { Content = "Войти", Height = 30 }
                    }
                }
            };
            
            var btn = (loginDialog.Content as StackPanel).Children[4] as Button;
            btn.Click += (s, args) =>
            {
                var loginBox = (loginDialog.Content as StackPanel).Children[1] as TextBox;
                var passBox = (loginDialog.Content as StackPanel).Children[3] as PasswordBox;
                
                var user = _db.Users.FirstOrDefault(u => u.Login == loginBox.Text && u.Password == passBox.Password);
                if (user != null)
                {
                    var role = _db.StuffRoles.FirstOrDefault(r => r.Id == user.RoleId);
                    _currentRole = role?.Type?.ToLower() ?? "client";
                    txtUserInfo.Text = $"{loginBox.Text} ({_currentRole})";
                    loginDialog.Close();
                    
                    // Обновляем UI
                    bool isStaff = _currentRole == "manager" || _currentRole == "admin";
                    filterPanel.Visibility = isStaff ? Visibility.Visible : Visibility.Collapsed;
                    btnOrders.Visibility = isStaff ? Visibility.Visible : Visibility.Collapsed;
                    
                    bool isAdmin = _currentRole == "admin";
                    btnAdd.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
                    btnEdit.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
                    btnDelete.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
                    
                    btnLogin.Visibility = Visibility.Collapsed;
                    btnLogout.Visibility = Visibility.Visible;
                    
                    LoadProducts();
                }
                else
                {
                    MessageBox.Show("Неверный логин или пароль!");
                }
            };
            
            loginDialog.ShowDialog();
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            _currentRole = "guest";
            txtUserInfo.Text = "Гость";
            filterPanel.Visibility = Visibility.Collapsed;
            btnOrders.Visibility = Visibility.Collapsed;
            btnAdd.Visibility = Visibility.Collapsed;
            btnEdit.Visibility = Visibility.Collapsed;
            btnDelete.Visibility = Visibility.Collapsed;
            btnLogin.Visibility = Visibility.Visible;
            btnLogout.Visibility = Visibility.Collapsed;
            txtSearch.Text = "";
            cmbSort.SelectedIndex = 0;
            LoadProducts();
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Добавление товара - напишите если нужно");
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgProducts.SelectedItem == null) { MessageBox.Show("Выберите товар"); return; }
            MessageBox.Show("Редактирование товара");
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgProducts.SelectedItem == null) { MessageBox.Show("Выберите товар"); return; }
            if (MessageBox.Show("Удалить?", "Да/Нет", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                LoadProducts();
        }

        private void BtnOrders_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Заказы - можно реализовать при необходимости");
        }
    }
}
