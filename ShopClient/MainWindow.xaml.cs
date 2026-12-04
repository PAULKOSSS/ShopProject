using ShopClient.Pages;
using ShopClient.Services;
using System.Windows;
using System.Windows.Controls;

namespace ShopClient
{
    public partial class MainWindow : Window
    {
        public static MainWindow Instance { get; private set; } = null!;

        public MainWindow()
        {
            InitializeComponent();
            Instance = this;
            UpdateHeaderState();
            // При старте сразу открываем страницу входа (оттуда можно войти или нажать "Продолжить как гость")
            NavigateTo(new LoginPage());
        }

        public void NavigateTo(Page page)
        {
            MainFrame.Navigate(page);
        }

        // Обновление видимости кнопок в зависимости от роли пользователя
        public void UpdateHeaderState()
        {
            if (UserSession.IsAuthorized)
            {
                TxtUserInfo.Text = $"{UserSession.Login} ({UserSession.Role})";
                BtnAuthAction.Content = "Выйти";

                BtnFavorites.Visibility = Visibility.Visible;
                BtnCart.Visibility = Visibility.Visible;
                BtnMyOrders.Visibility = Visibility.Visible;
                BtnAdmin.Visibility = UserSession.IsManagerOrAdmin ? Visibility.Visible : Visibility.Collapsed;
            }
            else
            {
                TxtUserInfo.Text = "Гость";
                BtnAuthAction.Content = "Войти / Регистрация";

                // По ТЗ гостю недоступны корзина, избранное и заказы
                BtnFavorites.Visibility = Visibility.Collapsed;
                BtnCart.Visibility = Visibility.Collapsed;
                BtnMyOrders.Visibility = Visibility.Collapsed;
                BtnAdmin.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnCatalog_Click(object sender, RoutedEventArgs e) => NavigateTo(new CatalogPage());
        private void BtnFavorites_Click(object sender, RoutedEventArgs e) => NavigateTo(new FavoritesPage());
        private void BtnCart_Click(object sender, RoutedEventArgs e) => NavigateTo(new CartPage());
        private void BtnMyOrders_Click(object sender, RoutedEventArgs e) => NavigateTo(new OrdersPage());
        private void BtnAdmin_Click(object sender, RoutedEventArgs e) => NavigateTo(new AdminPage());

        private void BtnAuthAction_Click(object sender, RoutedEventArgs e)
        {
            if (UserSession.IsAuthorized)
            {
                UserSession.Clear();
                UpdateHeaderState();
            }
            NavigateTo(new LoginPage());
        }
    }
}