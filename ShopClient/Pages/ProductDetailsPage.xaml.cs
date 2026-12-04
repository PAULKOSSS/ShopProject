using ShopClient.Models;
using ShopClient.Services;
using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ShopClient.Pages
{
    public partial class ProductDetailsPage : Page
    {
        private readonly int _productId;
        private ProductDto? _product;

        public ProductDetailsPage(int productId)
        {
            InitializeComponent();
            _productId = productId;
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            PanelAddReview.Visibility = UserSession.IsAuthorized ? Visibility.Visible : Visibility.Collapsed;
            await LoadProductDataAsync();
            await LoadReviewsAsync();
        }

        private async Task LoadProductDataAsync()
        {
            try
            {
                _product = await ApiService.GetProductByIdAsync(_productId);
                if (_product == null)
                {
                    MessageBox.Show("Товар не найден.");
                    MainWindow.Instance.NavigateTo(new CatalogPage());
                    return;
                }

                TxtName.Text = _product.Name;
                TxtCategory.Text = $"Категория: {_product.CategoryName}";
                TxtRating.Text = $"Рейтинг: {_product.RatingText} | {_product.AvailabilityText}";
                TxtPrice.Text = $"{_product.Price:N0} ₽";
                TxtDescription.Text = string.IsNullOrWhiteSpace(_product.Description) ? "Без описания" : _product.Description;
                ImgProduct.Source = _product.ImageSource;

                CmbVariants.ItemsSource = _product.ProductVariants;
                if (_product.ProductVariants.Count > 0)
                    CmbVariants.SelectedIndex = 0;

                BtnAddToCart.IsEnabled = _product.CanBuy;
                BtnBuyNow.IsEnabled = _product.CanBuy;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товара: {ex.Message}");
            }
        }

        private async Task LoadReviewsAsync()
        {
            try
            {
                var reviews = await ApiService.GetReviewsByProductAsync(_productId);
                ListReviews.ItemsSource = reviews;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки отзывов: {ex.Message}");
            }
        }

        private bool TryGetSelectedVariantAndQty(out ProductVariantDto? variant, out int qty)
        {
            variant = CmbVariants.SelectedItem as ProductVariantDto;
            qty = 0;

            if (!UserSession.IsAuthorized)
            {
                MessageBox.Show("Войдите в аккаунт, чтобы совершать покупки.");
                return false;
            }
            if (variant == null)
            {
                MessageBox.Show("Выберите вариант товара.");
                return false;
            }
            if (!int.TryParse(TxtQuantity.Text, out qty) || qty <= 0)
            {
                MessageBox.Show("Укажите корректное количество (больше 0).");
                return false;
            }
            return true;
        }

        private async void BtnAddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (!TryGetSelectedVariantAndQty(out var variant, out int qty)) return;

            var error = await ApiService.AddToCartAsync(variant!.Id, qty);
            if (error != null)
                MessageBox.Show(error, "Ошибка");
            else
                MessageBox.Show("Товар добавлен в корзину!", "Успех");
        }

        private async void BtnBuyNow_Click(object sender, RoutedEventArgs e)
        {
            if (!TryGetSelectedVariantAndQty(out var variant, out int qty)) return;

            var error = await ApiService.AddToCartAsync(variant!.Id, qty);
            if (error != null)
            {
                MessageBox.Show(error, "Ошибка");
                return;
            }

            MainWindow.Instance.NavigateTo(new CartPage());
        }

        private async void BtnAddFavorite_Click(object sender, RoutedEventArgs e)
        {
            if (!UserSession.IsAuthorized)
            {
                MessageBox.Show("Войдите в аккаунт, чтобы пользоваться избранным.");
                return;
            }

            var error = await ApiService.AddToFavoritesAsync(_productId);
            if (error != null)
                MessageBox.Show(error, "Ошибка");
            else
                MessageBox.Show("Добавлено в избранное!");
        }

        private async void BtnSendReview_Click(object sender, RoutedEventArgs e)
        {
            int rating = CmbRating.SelectedIndex + 1;
            string? comment = string.IsNullOrWhiteSpace(TxtReviewComment.Text) ? null : TxtReviewComment.Text.Trim();

            var error = await ApiService.CreateReviewAsync(new CreateReviewRequest(_productId, rating, comment));
            if (error != null)
            {
                MessageBox.Show(error, "Ошибка");
                return;
            }

            TxtReviewComment.Clear();
            await LoadProductDataAsync();
            await LoadReviewsAsync();
        }

        private async void BtnDeleteReview_Click(object sender, RoutedEventArgs e)
        {
            e.Handled = true;

            if (sender is Button btn && btn.Tag is ReviewDto review)
            {
                if (!UserSession.IsManagerOrAdmin && review.UserId != UserSession.UserId)
                {
                    MessageBox.Show("Вы можете удалить только свой собственный отзыв.");
                    return;
                }

                var error = await ApiService.DeleteReviewAsync(review.Id);
                if (error != null)
                {
                    MessageBox.Show(error, "Ошибка");
                    return;
                }

                await LoadProductDataAsync();
                await LoadReviewsAsync();
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            MainWindow.Instance.NavigateTo(new CatalogPage());
        }
    }
}