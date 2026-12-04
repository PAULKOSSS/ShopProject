using ShopClient.Models;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ShopClient.Services
{
    public static class ApiService
    {
        private static readonly HttpClient _http = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:5229/")
        };

        private static readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        //Перед каждым запросом обновляем заголовок авторизации
        private static void AttachToken()
        {
            if (UserSession.IsAuthorized)
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", UserSession.Token);
            else
                _http.DefaultRequestHeaders.Authorization = null;
        }

        //Чтение текста ошибки от сервера
        private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
        {
            if (response.StatusCode == HttpStatusCode.Forbidden)
                return "Недостаточно прав для выполнения этого действия (403 Forbidden).";
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return "Необходимо войти в аккаунт (401 Unauthorized).";

            try
            {
                var errObj = await response.Content.ReadFromJsonAsync<ApiError>(_jsonOptions);
                if (errObj != null && !string.IsNullOrWhiteSpace(errObj.Error))
                    return errObj.Error;
            }
            catch { }

            string raw = await response.Content.ReadAsStringAsync();
            return string.IsNullOrWhiteSpace(raw) ? $"Ошибка сервера: {(int)response.StatusCode}" : raw;
        }

        //Авторизация/регистрация
        public static async Task<string?> LoginAsync(string login, string password)
        {
            AttachToken();
            var response = await _http.PostAsJsonAsync("api/auth/login", new LoginRequest(login, password));
            if (!response.IsSuccessStatusCode)
                return await ReadErrorAsync(response);

            var data = await response.Content.ReadFromJsonAsync<AuthResponse>(_jsonOptions);
            if (data == null) return "Пустой ответ от сервера.";

            UserSession.SetSession(data.Token, data.Login, data.Role);
            return null;
        }

        public static async Task<string?> RegisterAsync(RegisterRequest req)
        {
            AttachToken();
            var response = await _http.PostAsJsonAsync("api/auth/register", req);
            if (!response.IsSuccessStatusCode)
                return await ReadErrorAsync(response);

            return null;
        }

        //Категории
        public static async Task<List<CategoryDto>> GetCategoriesAsync()
        {
            AttachToken();
            return await _http.GetFromJsonAsync<List<CategoryDto>>("api/categories", _jsonOptions) ?? new();
        }

        public static async Task<string?> CreateCategoryAsync(string name)
        {
            AttachToken();
            var resp = await _http.PostAsJsonAsync("api/categories", new CategoryRequest(name));
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> UpdateCategoryAsync(int id, string name)
        {
            AttachToken();
            var resp = await _http.PutAsJsonAsync($"api/categories/{id}", new CategoryRequest(name));
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        //Пункты
        public static async Task<List<PickupPointDto>> GetPickupPointsAsync()
        {
            AttachToken();
            return await _http.GetFromJsonAsync<List<PickupPointDto>>("api/pickup-points", _jsonOptions) ?? new();
        }

        public static async Task<string?> CreatePickupPointAsync(string address, string? desc)
        {
            AttachToken();
            var resp = await _http.PostAsJsonAsync("api/pickup-points", new PickupPointRequest(address, desc));
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> UpdatePickupPointAsync(int id, string address, string? desc)
        {
            AttachToken();
            var resp = await _http.PutAsJsonAsync($"api/pickup-points/{id}", new PickupPointRequest(address, desc));
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> DeletePickupPointAsync(int id)
        {
            AttachToken();
            var resp = await _http.DeleteAsync($"api/pickup-points/{id}");
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        //Продукты
        public static async Task<List<ProductDto>> GetProductsAsync(string? search = null, int? categoryId = null, decimal? minPrice = null, decimal? maxPrice = null, bool? isOnlyAvailable = null)
        {
            AttachToken();
            var queryParams = new List<string>();
            if (!string.IsNullOrWhiteSpace(search)) queryParams.Add($"search={Uri.EscapeDataString(search)}");
            if (categoryId.HasValue && categoryId.Value > 0) queryParams.Add($"categoryId={categoryId.Value}");
            if (minPrice.HasValue) queryParams.Add($"minPrice={minPrice.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            if (maxPrice.HasValue) queryParams.Add($"maxPrice={maxPrice.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            if (isOnlyAvailable.HasValue) queryParams.Add($"isOnlyAvailable={isOnlyAvailable.Value.ToString().ToLower()}");

            string url = "api/products" + (queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "");
            return await _http.GetFromJsonAsync<List<ProductDto>>(url, _jsonOptions) ?? new();
        }

        public static async Task<ProductDto?> GetProductByIdAsync(int id)
        {
            AttachToken();
            return await _http.GetFromJsonAsync<ProductDto>($"api/products/{id}", _jsonOptions);
        }

        public static async Task<string?> CreateProductAsync(CreateProductRequest req)
        {
            AttachToken();
            var resp = await _http.PostAsJsonAsync("api/products", req);
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> UpdateProductAsync(int id, UpdateProductRequest req)
        {
            AttachToken();
            var resp = await _http.PutAsJsonAsync($"api/products/{id}", req);
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> UpdateProductAvailabilityAsync(int id, bool isAvailable)
        {
            AttachToken();
            var content = new StringContent(JsonSerializer.Serialize(new UpdateAvailabilityRequest(isAvailable)), Encoding.UTF8, "application/json");
            var resp = await _http.PatchAsync($"api/products/{id}/availability", content);
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> AddProductVariantAsync(int productId, string sizeOrPackage, int stock)
        {
            AttachToken();
            var resp = await _http.PostAsJsonAsync($"api/products/{productId}/variants", new CreateProductVariantRequest(sizeOrPackage, stock));
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> UpdateVariantStockAsync(int variantId, int stock)
        {
            AttachToken();
            var content = new StringContent(JsonSerializer.Serialize(new UpdateStockRequest(stock)), Encoding.UTF8, "application/json");
            var resp = await _http.PatchAsync($"api/products/variants/{variantId}/stock", content);
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        //Корзина
        public static async Task<CartResponseDto> GetCartAsync()
        {
            AttachToken();
            return await _http.GetFromJsonAsync<CartResponseDto>("api/cart", _jsonOptions) ?? new CartResponseDto();
        }

        public static async Task<string?> AddToCartAsync(int productVariantId, int quantity)
        {
            AttachToken();
            var resp = await _http.PostAsJsonAsync("api/cart", new AddToCartRequest(productVariantId, quantity));
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> UpdateCartItemAsync(int cartItemId, int quantity)
        {
            AttachToken();
            var resp = await _http.PutAsJsonAsync($"api/cart/{cartItemId}", new UpdateCartItemRequest(quantity));
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> RemoveCartItemAsync(int cartItemId)
        {
            AttachToken();
            var resp = await _http.DeleteAsync($"api/cart/{cartItemId}");
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> ClearCartAsync()
        {
            AttachToken();
            var resp = await _http.DeleteAsync("api/cart");
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        //Избранное
        public static async Task<List<ProductDto>> GetFavoritesAsync()
        {
            AttachToken();
            return await _http.GetFromJsonAsync<List<ProductDto>>("api/favorites", _jsonOptions) ?? new();
        }

        public static async Task<string?> AddToFavoritesAsync(int productId)
        {
            AttachToken();
            var resp = await _http.PostAsync($"api/favorites/{productId}", null);
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> RemoveFromFavoritesAsync(int productId)
        {
            AttachToken();
            var resp = await _http.DeleteAsync($"api/favorites/{productId}");
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> MoveFavoriteToCartAsync(int productId, int variantId, int quantity = 1)
        {
            AttachToken();
            var resp = await _http.PostAsJsonAsync($"api/favorites/{productId}/to-cart", new AddToCartRequest(variantId, quantity));
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        //Заказы
        public static async Task<string?> CreateOrderAsync(CreateOrderRequest req)
        {
            AttachToken();
            var resp = await _http.PostAsJsonAsync("api/orders", req);
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<List<OrderDto>> GetMyOrdersAsync()
        {
            AttachToken();
            return await _http.GetFromJsonAsync<List<OrderDto>>("api/orders/my", _jsonOptions) ?? new();
        }

        public static async Task<List<OrderDto>> GetAllOrdersAsync(string? status = null)
        {
            AttachToken();
            string url = string.IsNullOrWhiteSpace(status) || status == "Все"
                ? "api/orders"
                : $"api/orders?status={Uri.EscapeDataString(status)}";
            return await _http.GetFromJsonAsync<List<OrderDto>>(url, _jsonOptions) ?? new();
        }

        public static async Task<string?> CancelOrderAsync(int orderId)
        {
            AttachToken();
            var resp = await _http.PatchAsync($"api/orders/{orderId}/cancel", null);
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> UpdateOrderStatusAsync(int orderId, string status)
        {
            AttachToken();
            var content = new StringContent(JsonSerializer.Serialize(new UpdateOrderStatusRequest(status)), Encoding.UTF8, "application/json");
            var resp = await _http.PatchAsync($"api/orders/{orderId}/status", content);
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        //Отзывы
        public static async Task<List<ReviewDto>> GetReviewsByProductAsync(int productId)
        {
            AttachToken();
            return await _http.GetFromJsonAsync<List<ReviewDto>>($"api/reviews/product/{productId}", _jsonOptions) ?? new();
        }

        public static async Task<string?> CreateReviewAsync(CreateReviewRequest req)
        {
            AttachToken();
            var resp = await _http.PostAsJsonAsync("api/reviews", req);
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }

        public static async Task<string?> DeleteReviewAsync(int reviewId)
        {
            AttachToken();
            var resp = await _http.DeleteAsync($"api/reviews/{reviewId}");
            return resp.IsSuccessStatusCode ? null : await ReadErrorAsync(resp);
        }
    }
}