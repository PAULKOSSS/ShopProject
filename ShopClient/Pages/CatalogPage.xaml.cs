using ShopClient.Models;
using ShopClient.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ShopClient.Pages
{
    public partial class CatalogPage : Page
    {
        public CatalogPage()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadCategoriesAsync();
            await LoadProductsAsync();
        }

        private async Task LoadCategoriesAsync()
        {
            try
            {
                var categories = await ApiService.GetCategoriesAsync();
                var list = new List<CategoryDto> { new CategoryDto(0, "Все категории") };
                list.AddRange(categories);
                CmbCategory.ItemsSource = list;
                CmbCategory.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки категорий: {ex.Message}");
            }
        }

        private async Task LoadProductsAsync()
        {
            try
            {
                string? search = string.IsNullOrWhiteSpace(TxtSearch.Text) ? null : TxtSearch.Text.Trim();
                int? categoryId = (CmbCategory.SelectedItem is CategoryDto cat && cat.Id > 0) ? cat.Id : null;

                decimal? minPrice = decimal.TryParse(TxtMinPrice.Text, out var min) ? min : null;
                decimal? maxPrice = decimal.TryParse(TxtMaxPrice.Text, out var max) ? max : null;

                var products = await ApiService.GetProductsAsync(search, categoryId, minPrice, maxPrice, isOnlyAvailable: true);
                ListProducts.ItemsSource = products;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товаров: {ex.Message}");
            }
        }

        private async void BtnFilter_Click(object sender, RoutedEventArgs e)
        {
            await LoadProductsAsync();
        }

        private async void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            TxtSearch.Clear();
            TxtMinPrice.Clear();
            TxtMaxPrice.Clear();
            CmbCategory.SelectedIndex = 0;
            await LoadProductsAsync();
        }

        private void ListProducts_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListProducts.SelectedItem is ProductDto product)
            {
                ListProducts.SelectedItem = null;
                MainWindow.Instance.NavigateTo(new ProductDetailsPage(product.Id));
            }
        }

        private void BtnOpenProduct_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is ProductDto product)
            {
                MainWindow.Instance.NavigateTo(new ProductDetailsPage(product.Id));
            }
        }

        private async void BtnAddFavorite_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;

            if (!UserSession.IsAuthorized)
            {
                MessageBox.Show("Чтобы добавить товар в избранное, войдите в аккаунт.", "Доступно после входа");
                return;
            }

            if (sender is Button btn && btn.Tag is ProductDto product)
            {
                var error = await ApiService.AddToFavoritesAsync(product.Id);
                if (error != null)
                    MessageBox.Show(error, "Ошибка");
                else
                    MessageBox.Show($"Товар «{product.Name}» добавлен в избранное!", "Готово");
            }
        }
    }
}