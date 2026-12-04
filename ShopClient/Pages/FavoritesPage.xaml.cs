using ShopClient.Models;
using ShopClient.Services;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace ShopClient.Pages
{
    public partial class FavoritesPage : Page
    {
        public FavoritesPage()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadFavoritesAsync();
        }

        private async Task LoadFavoritesAsync()
        {
            try
            {
                var items = await ApiService.GetFavoritesAsync();
                ListFavorites.ItemsSource = items;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки избранного: {ex.Message}");
            }
        }

        private void ListFavorites_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListFavorites.SelectedItem is ProductDto product)
            {
                ListFavorites.SelectedItem = null;
                MainWindow.Instance.NavigateTo(new ProductDetailsPage(product.Id));
            }
        }

        private async void BtnMoveToCart_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is not Button btn || btn.Tag is not ProductDto product) return;

            ProductVariantDto? selectedVariant = null;
            if (VisualTreeHelper.GetParent(btn) is StackPanel panel)
            {
                foreach (var child in panel.Children)
                {
                    if (child is ComboBox cmb && cmb.SelectedItem is ProductVariantDto v)
                    {
                        selectedVariant = v;
                        break;
                    }
                }
            }

            if (selectedVariant == null)
            {
                MessageBox.Show("У товара нет доступных вариантов для добавления в корзину.");
                return;
            }

            var error = await ApiService.MoveFavoriteToCartAsync(product.Id, selectedVariant.Id, 1);
            if (error != null)
            {
                MessageBox.Show(error, "Ошибка");
                return;
            }

            MessageBox.Show($"Товар «{product.Name}» перенесён в корзину!");
            await LoadFavoritesAsync();
        }

        private async void BtnRemoveFavorite_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;
            if (sender is Button btn && btn.Tag is ProductDto product)
            {
                var error = await ApiService.RemoveFromFavoritesAsync(product.Id);
                if (error != null)
                    MessageBox.Show(error, "Ошибка");
                else
                    await LoadFavoritesAsync();
            }
        }
    }
}