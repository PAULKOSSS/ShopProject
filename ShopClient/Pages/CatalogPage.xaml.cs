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
    public partial class CatalogPage : Page
    {
        private List<ProductDto> _currentProducts = new();
        private bool _isUpdating = false;

        public CatalogPage()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            _isUpdating = true;
            await LoadCategoriesAsync();
            _isUpdating = false;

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

                _currentProducts = await ApiService.GetProductsAsync(search, categoryId, minPrice, maxPrice, isOnlyAvailable: true);
                ApplySorting();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товаров: {ex.Message}");
            }
        }

        private void ApplySorting()
        {
            if (ListProducts == null || CmbSort == null) return;

            IEnumerable<ProductDto> sorted = CmbSort.SelectedIndex switch
            {
                1 => _currentProducts.OrderBy(p => p.Price),
                2 => _currentProducts.OrderByDescending(p => p.Price),
                3 => _currentProducts.OrderByDescending(p => p.AverageRating),
                4 => _currentProducts.OrderBy(p => p.Name),
                _ => _currentProducts
            };

            ListProducts.ItemsSource = sorted.ToList();
        }

        private async void Filter_Changed(object sender, EventArgs e)
        {
            if (_isUpdating || !IsLoaded) return;
            await LoadProductsAsync();
        }

        private void CmbSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdating || !IsLoaded) return;
            ApplySorting();
        }

        private async void BtnReset_Click(object sender, RoutedEventArgs e)
        {
            _isUpdating = true;
            TxtSearch.Clear();
            TxtMinPrice.Clear();
            TxtMaxPrice.Clear();
            CmbCategory.SelectedIndex = 0;
            CmbSort.SelectedIndex = 0;
            _isUpdating = false;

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