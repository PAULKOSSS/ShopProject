using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ShopClient.Models
{
    //Единый формат ошибки от сервера
    public record ApiError(string Error);

    //Авторизация/регистрация
    public record RegisterRequest(string Login, string Password, string SecPassword, string PhoneNumber, string? DeliveryAddress);
    public record LoginRequest(string Login, string Password);
    public record AuthResponse(string Token, string Login, string Role);

    //Категории и пункты 
    public record CategoryDto(int Id, string Name);
    public record CategoryRequest(string Name);

    public record PickupPointDto(int Id, string Address, string? Description)
    {
        public string DisplayText => string.IsNullOrWhiteSpace(Description) ? Address : $"{Address} ({Description})";
    }
    public record PickupPointRequest(string Address, string? Description);

    //Продукты
    public record ProductVariantDto(int Id, string SizeOrPackage, int QuantityInStock)
    {
        public string DisplayText => $"{SizeOrPackage} (остаток: {QuantityInStock} шт.)";
    }

    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public bool IsAvailable { get; set; }
        public decimal AverageRating { get; set; }
        public List<ProductVariantDto> ProductVariants { get; set; } = new();

        //Свойства для вычисления
        public int TotalStock
        {
            get
            {
                int sum = 0;
                foreach (var v in ProductVariants) sum += v.QuantityInStock;
                return sum;
            }
        }

        public bool CanBuy => IsAvailable && TotalStock > 0;
        public string AvailabilityText => CanBuy ? $"В наличии ({TotalStock} шт.)" : "Нет в наличии";
        public string AvailabilityColor => CanBuy ? "#2E7D32" : "#C62828";
        public string RatingText => AverageRating > 0 ? $"★ {AverageRating:0.0}" : "Нет оценок";

        // Загрузка картинки из локальной папки проекта
        public ImageSource? ImageSource
        {
            get
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(ImagePath)) return null;
                    string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ImagePath);
                    if (!File.Exists(fullPath)) return null;

                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(fullPath, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    return bitmap;
                }
                catch
                {
                    return null;
                }
            }
        }
    }

    public record CreateProductVariantRequest(string SizeOrPackage, int QuantityInStock);
    public record CreateProductRequest(string Name, string? Description, decimal Price, int CategoryId, string? ImagePath, bool IsAvailable, List<CreateProductVariantRequest> ProductVariants);
    public record UpdateProductRequest(string Name, string? Description, decimal Price, int CategoryId, string? ImagePath);
    public record UpdateAvailabilityRequest(bool IsAvailable);
    public record UpdateStockRequest(int QuantityInStock);

    //Карточка товара
    public class CartItemDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string? ImagePath { get; set; }
        public int ProductVariantId { get; set; }
        public string SizeOrPackage { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }
        public decimal SubTotal { get; set; }
        public int QuantityInStock { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class CartResponseDto
    {
        public List<CartItemDto> Items { get; set; } = new();
        public decimal TotalPrice { get; set; }
    }

    public record AddToCartRequest(int ProductVariantId, int Quantity);
    public record UpdateCartItemRequest(int Quantity);

    //Заказы
    public record CreateOrderRequest(string DeliveryType, int? PickupPointId, string? DeliveryAddress);
    public record UpdateOrderStatusRequest(string Status);

    public class OrderItemDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int ProductVariantId { get; set; }
        public string SizeOrPackage { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal SubTotal { get; set; }
    }

    public class OrderDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string UserLogin { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string DeliveryType { get; set; } = string.Empty;
        public int? PickupPointId { get; set; }
        public string? PickupPointAddress { get; set; }
        public string? DeliveryAddress { get; set; }
        public decimal TotalAmount { get; set; }
        public List<OrderItemDto> Items { get; set; } = new();

        public string DeliveryDisplay => DeliveryType == "Pickup"
            ? $"Самовывоз: {PickupPointAddress}"
            : $"Доставка курьером: {DeliveryAddress}";

        public bool CanCancel => Status == "Оформлен";
    }

    //Отзывы
    public record CreateReviewRequest(int ProductId, int Rating, string? Comment);

    public class ReviewDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int UserId { get; set; }
        public string UserLogin { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }

        public string StarsDisplay => new string('★', Rating) + new string('☆', 5 - Rating);
    }
}