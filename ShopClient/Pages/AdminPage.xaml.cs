using ShopClient.Models;
using ShopClient.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace ShopClient.Pages
{
    public partial class AdminPage : Page
    {
        private OrderDto? _selectedOrder;
        private ProductDto? _selectedProduct;
        private CategoryDto? _selectedCategory;
        private PickupPointDto? _selectedPoint;

        public AdminPage()
        {
            InitializeComponent();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            bool isAdmin = UserSession.IsAdmin;
            TabProducts.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            TabCategories.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            TabPickupPoints.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;

            await LoadAdminOrdersAsync();
            if (isAdmin)
            {
                await LoadCategoriesAsync();
                await LoadAdminProductsAsync();
                await LoadPickupPointsAsync();
            }
        }

        //Заказы
        private async Task LoadAdminOrdersAsync()
        {
            try
            {
                string? filter = (CmbOrderStatusFilter.SelectedItem as ComboBoxItem)?.Content?.ToString();
                ListAdminOrders.ItemsSource = await ApiService.GetAllOrdersAsync(filter);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заказов: {ex.Message}");
            }
        }

        private async void CmbOrderStatusFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) await LoadAdminOrdersAsync();
        }

        private void ListAdminOrders_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListAdminOrders.SelectedItem is not OrderDto order) return;

            _selectedOrder = order;
            TxtAdminOrderTitle.Text = $"Заказ №{order.Id} ({order.UserLogin})";
            ListAdminOrderItems.ItemsSource = order.Items;

            foreach (ComboBoxItem item in CmbNewOrderStatus.Items)
            {
                if (item.Content?.ToString() == order.Status)
                {
                    CmbNewOrderStatus.SelectedItem = item;
                    break;
                }
            }
        }

        private async void BtnUpdateOrderStatus_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedOrder == null)
            {
                MessageBox.Show("Выберите заказ из списка.");
                return;
            }
            string? newStatus = (CmbNewOrderStatus.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (string.IsNullOrWhiteSpace(newStatus)) return;

            var error = await ApiService.UpdateOrderStatusAsync(_selectedOrder.Id, newStatus);
            if (error != null)
            {
                MessageBox.Show(error, "Ошибка");
                return;
            }

            MessageBox.Show("Статус заказа обновлён!");
            await LoadAdminOrdersAsync();
        }

        //Товары
        private async Task LoadAdminProductsAsync()
        {
            try
            {
                ListAdminProducts.ItemsSource = await ApiService.GetProductsAsync(isOnlyAvailable: null);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товаров: {ex.Message}");
            }
        }

        private void ListAdminProducts_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListAdminProducts.SelectedItem is not ProductDto prod) return;

            _selectedProduct = prod;
            TxtProductFormTitle.Text = $"Редактирование (ID: {prod.Id})";
            BtnSaveProduct.Content = "Сохранить изменения";

            TxtProdName.Text = prod.Name;
            TxtProdPrice.Text = prod.Price.ToString();
            TxtProdImage.Text = prod.ImagePath ?? string.Empty;
            TxtProdDesc.Text = prod.Description ?? string.Empty;

            if (CmbProdCategory.ItemsSource is List<CategoryDto> cats)
            {
                CmbProdCategory.SelectedItem = cats.Find(c => c.Id == prod.CategoryId);
            }

            PanelInitialVariant.Visibility = Visibility.Collapsed;
            PanelExistingProductControls.Visibility = Visibility.Visible;
            BtnToggleAvailable.Content = prod.IsAvailable ? "Сделать недоступным (скрыть)" : "Сделать доступным (показать)";
            ListProdVariants.ItemsSource = prod.ProductVariants;
        }

        private void BtnClearProductForm_Click(object sender, RoutedEventArgs e)
        {
            _selectedProduct = null;
            ListAdminProducts.SelectedItem = null;
            TxtProductFormTitle.Text = "Новый товар";
            BtnSaveProduct.Content = "Создать товар";

            TxtProdName.Clear();
            TxtProdPrice.Clear();
            TxtProdImage.Clear();
            TxtProdDesc.Clear();
            TxtInitVariantSize.Clear();
            TxtInitVariantStock.Clear();

            PanelInitialVariant.Visibility = Visibility.Visible;
            PanelExistingProductControls.Visibility = Visibility.Collapsed;
        }

        private async void BtnSaveProduct_Click(object sender, RoutedEventArgs e)
        {
            string name = TxtProdName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name) || CmbProdCategory.SelectedItem is not CategoryDto cat || !decimal.TryParse(TxtProdPrice.Text, out decimal price))
            {
                MessageBox.Show("Заполните название, категорию и корректную цену.");
                return;
            }

            string? imagePath = string.IsNullOrWhiteSpace(TxtProdImage.Text) ? null : TxtProdImage.Text.Trim();
            string? desc = string.IsNullOrWhiteSpace(TxtProdDesc.Text) ? null : TxtProdDesc.Text.Trim();

            if (_selectedProduct == null)
            {

                string size = TxtInitVariantSize.Text.Trim();
                if (string.IsNullOrWhiteSpace(size) || !int.TryParse(TxtInitVariantStock.Text, out int stock) || stock < 0)
                {
                    MessageBox.Show("Укажите название варианта/упаковки и начальный остаток.");
                    return;
                }

                var req = new CreateProductRequest(name, desc, price, cat.Id, imagePath, true,
                    new List<CreateProductVariantRequest> { new(size, stock) });

                var error = await ApiService.CreateProductAsync(req);
                if (error != null) { MessageBox.Show(error, "Ошибка"); return; }

                MessageBox.Show("Товар создан!");
                BtnClearProductForm_Click(sender, e);
            }
            else
            {
                var req = new UpdateProductRequest(name, desc, price, cat.Id, imagePath);
                var error = await ApiService.UpdateProductAsync(_selectedProduct.Id, req);
                if (error != null) { MessageBox.Show(error, "Ошибка"); return; }

                MessageBox.Show("Товар обновлён!");
            }

            await LoadAdminProductsAsync();
        }

        private async void BtnToggleAvailable_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProduct == null) return;

            var error = await ApiService.UpdateProductAvailabilityAsync(_selectedProduct.Id, !_selectedProduct.IsAvailable);
            if (error != null) { MessageBox.Show(error, "Ошибка"); return; }

            await LoadAdminProductsAsync();
            BtnClearProductForm_Click(sender, e);
        }

        private async void BtnUpdateStock_Click(object sender, RoutedEventArgs e)
        {
            if (ListProdVariants.SelectedItem is not ProductVariantDto variant || !int.TryParse(TxtNewStock.Text, out int stock) || stock < 0)
            {
                MessageBox.Show("Выберите вариант из списка и введите новое количество.");
                return;
            }

            var error = await ApiService.UpdateVariantStockAsync(variant.Id, stock);
            if (error != null) { MessageBox.Show(error, "Ошибка"); return; }

            MessageBox.Show("Остаток обновлён!");
            TxtNewStock.Clear();
            await LoadAdminProductsAsync();
        }

        private async void BtnAddVariant_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedProduct == null) return;
            string size = TxtAddVarName.Text.Trim();
            if (string.IsNullOrWhiteSpace(size) || !int.TryParse(TxtAddVarStock.Text, out int stock) || stock < 0)
            {
                MessageBox.Show("Укажите название нового варианта и количество на складе.");
                return;
            }

            var error = await ApiService.AddProductVariantAsync(_selectedProduct.Id, size, stock);
            if (error != null) { MessageBox.Show(error, "Ошибка"); return; }

            MessageBox.Show("Вариант добавлен!");
            TxtAddVarName.Clear();
            TxtAddVarStock.Clear();
            await LoadAdminProductsAsync();
        }

        //Категории
        private async Task LoadCategoriesAsync()
        {
            var cats = await ApiService.GetCategoriesAsync();
            ListAdminCategories.ItemsSource = cats;
            CmbProdCategory.ItemsSource = cats;
        }

        private void ListAdminCategories_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListAdminCategories.SelectedItem is CategoryDto cat)
            {
                _selectedCategory = cat;
                TxtCategoryName.Text = cat.Name;
            }
        }

        private async void BtnAddCategory_Click(object sender, RoutedEventArgs e)
        {
            string name = TxtCategoryName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name)) return;

            var error = await ApiService.CreateCategoryAsync(name);
            if (error != null) { MessageBox.Show(error, "Ошибка"); return; }

            TxtCategoryName.Clear();
            await LoadCategoriesAsync();
        }

        private async void BtnEditCategory_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCategory == null || string.IsNullOrWhiteSpace(TxtCategoryName.Text)) return;

            var error = await ApiService.UpdateCategoryAsync(_selectedCategory.Id, TxtCategoryName.Text.Trim());
            if (error != null) { MessageBox.Show(error, "Ошибка"); return; }

            await LoadCategoriesAsync();
        }

        //Пункты
        private async Task LoadPickupPointsAsync()
        {
            ListAdminPickupPoints.ItemsSource = await ApiService.GetPickupPointsAsync();
        }

        private void ListAdminPickupPoints_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ListAdminPickupPoints.SelectedItem is PickupPointDto pt)
            {
                _selectedPoint = pt;
                TxtPointAddress.Text = pt.Address;
                TxtPointDesc.Text = pt.Description ?? string.Empty;
            }
        }

        private async void BtnAddPoint_Click(object sender, RoutedEventArgs e)
        {
            string addr = TxtPointAddress.Text.Trim();
            if (string.IsNullOrWhiteSpace(addr)) return;

            var error = await ApiService.CreatePickupPointAsync(addr, TxtPointDesc.Text.Trim());
            if (error != null) { MessageBox.Show(error, "Ошибка"); return; }

            TxtPointAddress.Clear();
            TxtPointDesc.Clear();
            await LoadPickupPointsAsync();
        }

        private async void BtnEditPoint_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedPoint == null || string.IsNullOrWhiteSpace(TxtPointAddress.Text)) return;

            var error = await ApiService.UpdatePickupPointAsync(_selectedPoint.Id, TxtPointAddress.Text.Trim(), TxtPointDesc.Text.Trim());
            if (error != null) { MessageBox.Show(error, "Ошибка"); return; }

            await LoadPickupPointsAsync();
        }

        private async void BtnDeletePoint_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedPoint == null) return;

            var error = await ApiService.DeletePickupPointAsync(_selectedPoint.Id);
            if (error != null) { MessageBox.Show(error, "Ошибка"); return; }

            TxtPointAddress.Clear();
            TxtPointDesc.Clear();
            await LoadPickupPointsAsync();
        }
    }
}