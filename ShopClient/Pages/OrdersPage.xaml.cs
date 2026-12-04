using ShopClient.Models;
using ShopClient.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ShopClient.Pages
{
    public partial class OrdersPage : Page
    {
        private List<OrderDto> _allOrders = new();
        private OrderDto? _selectedOrder;

        public OrdersPage()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadOrdersAsync();
        }

        private async Task LoadOrdersAsync()
        {
            try
            {
                _allOrders = await ApiService.GetMyOrdersAsync();
                ApplySorting();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заказов: {ex.Message}");
            }
        }

        private void ApplySorting()
        {
            if (ListOrders == null) return;

            bool newestFirst = CmbSortDate.SelectedIndex == 0;
            var sorted = newestFirst
                ? _allOrders.OrderByDescending(o => o.OrderDate).ToList()
                : _allOrders.OrderBy(o => o.OrderDate).ToList();

            ListOrders.ItemsSource = sorted;
            if (sorted.Count > 0)
                ListOrders.SelectedIndex = 0;
            else
                ClearOrderDetails();
        }

        private void ClearOrderDetails()
        {
            _selectedOrder = null;
            TxtOrderHeader.Text = "Заказов пока нет";
            TxtOrderMeta.Text = string.Empty;
            TxtOrderTotal.Text = string.Empty;
            ListOrderItems.ItemsSource = null;
            BtnCancelOrder.Visibility = Visibility.Collapsed;
        }

        private void CmbSortDate_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplySorting();
        }

        private void ListOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListOrders.SelectedItem is not OrderDto order) return;

            _selectedOrder = order;
            TxtOrderHeader.Text = $"Состав заказа №{order.Id} ({order.Status})";
            TxtOrderMeta.Text = $"Дата: {order.OrderDate:dd.MM.yyyy HH:mm}\n{order.DeliveryDisplay}";
            TxtOrderTotal.Text = $"Итого оплачено: {order.TotalAmount:N0} ₽";
            ListOrderItems.ItemsSource = order.Items;

            BtnCancelOrder.Visibility = order.CanCancel ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void BtnCancelOrder_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOrder == null) return;

            var confirm = MessageBox.Show($"Вы действительно хотите отменить заказ №{_selectedOrder.Id}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            var error = await ApiService.CancelOrderAsync(_selectedOrder.Id);
            if (error != null)
            {
                MessageBox.Show(error, "Ошибка");
                return;
            }

            MessageBox.Show("Заказ отменён, товары возвращены на склад.", "Готово");
            await LoadOrdersAsync();
        }
    }
}