using ShopClient.Models;
using ShopClient.Services;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ShopClient.Pages
{
    public partial class CartPage : Page
    {
        private CartResponseDto _cart = new();

        public CartPage()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadPickupPointsAsync();
            await LoadCartAsync();
        }

        private async Task LoadPickupPointsAsync()
        {
            try
            {
                var points = await ApiService.GetPickupPointsAsync();
                CmbPickupPoints.ItemsSource = points;
                if (points.Count > 0)
                    CmbPickupPoints.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки ПВЗ: {ex.Message}");
            }
        }

        private async Task LoadCartAsync()
        {
            try
            {
                _cart = await ApiService.GetCartAsync();
                ListCartItems.ItemsSource = _cart.Items;
                TxtTotalPrice.Text = $"Итого: {_cart.TotalPrice:N0} ₽";

                bool hasItems = _cart.Items.Count > 0;
                BtnCreateOrder.IsEnabled = hasItems;

                // Правило ТЗ: если сумма <= 600 ₽, доступна только доставка в ПВЗ (доставка по адресу только при сумме > 600 ₽)
                bool canDeliver = _cart.TotalPrice > 600;
                RbDelivery.IsEnabled = canDeliver;
                if (!canDeliver && RbDelivery.IsChecked == true)
                {
                    RbPickup.IsChecked = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки корзины: {ex.Message}");
            }
        }

        private void DeliveryType_Changed(object sender, RoutedEventArgs e)
        {
            if (PanelPickup == null || PanelDelivery == null) return;

            if (RbPickup.IsChecked == true)
            {
                PanelPickup.Visibility = Visibility.Visible;
                PanelDelivery.Visibility = Visibility.Collapsed;
            }
            else
            {
                PanelPickup.Visibility = Visibility.Collapsed;
                PanelDelivery.Visibility = Visibility.Visible;
            }
        }

        private async void BtnPlus_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is Button btn && btn.Tag is CartItemDto item)
            {
                var error = await ApiService.UpdateCartItemAsync(item.Id, item.Quantity + 1);
                if (error != null)
                    MessageBox.Show(error, "Ошибка");
                else
                    await LoadCartAsync();
            }
        }

        private async void BtnMinus_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is Button btn && btn.Tag is CartItemDto item)
            {
                if (item.Quantity <= 1)
                {
                    var delErr = await ApiService.RemoveCartItemAsync(item.Id);
                    if (delErr != null) MessageBox.Show(delErr, "Ошибка");
                }
                else
                {
                    var updErr = await ApiService.UpdateCartItemAsync(item.Id, item.Quantity - 1);
                    if (updErr != null) MessageBox.Show(updErr, "Ошибка");
                }
                await LoadCartAsync();
            }
        }

        private async void BtnRemove_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is Button btn && btn.Tag is CartItemDto item)
            {
                var error = await ApiService.RemoveCartItemAsync(item.Id);
                if (error != null)
                    MessageBox.Show(error, "Ошибка");
                else
                    await LoadCartAsync();
            }
        }

        private async void BtnClearCart_Click(object sender, RoutedEventArgs e)
        {
            if (_cart.Items.Count == 0) return;

            var error = await ApiService.ClearCartAsync();
            if (error != null)
                MessageBox.Show(error, "Ошибка");
            else
                await LoadCartAsync();
        }

        private async void BtnCreateOrder_Click(object sender, RoutedEventArgs e)
        {
            if (_cart.Items.Count == 0)
            {
                MessageBox.Show("Корзина пуста.");
                return;
            }

            CreateOrderRequest req;
            if (RbPickup.IsChecked == true)
            {
                if (CmbPickupPoints.SelectedItem is not PickupPointDto point)
                {
                    MessageBox.Show("Выберите пункт выдачи.");
                    return;
                }
                req = new CreateOrderRequest("Pickup", point.Id, null);
            }
            else
            {
                string address = TxtDeliveryAddress.Text.Trim();
                if (string.IsNullOrWhiteSpace(address))
                {
                    MessageBox.Show("Укажите адрес доставки курьером.");
                    return;
                }
                req = new CreateOrderRequest("Delivery", null, address);
            }

            BtnCreateOrder.IsEnabled = false;
            try
            {
                var error = await ApiService.CreateOrderAsync(req);
                if (error != null)
                {
                    MessageBox.Show(error, "Ошибка оформления заказа");
                    return;
                }

                MessageBox.Show("Заказ успешно оформлен!", "Готово");
                MainWindow.Instance.NavigateTo(new OrdersPage());
            }
            finally
            {
                BtnCreateOrder.IsEnabled = true;
            }
        }
    }
}