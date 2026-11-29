using ShopApi.Models;
using ShopApi.DTO;
using Microsoft.EntityFrameworkCore;

namespace ShopApi.Services
{
    public class OrderService
    {
        private readonly ISRPO_PR4Context _context;
        public OrderService(ISRPO_PR4Context context)
        {
            _context = context;
        }

        public async Task<(OrderDtos.OrderResponse? Data, string? Error)> CreateOrderAsync(int userId, OrderDtos.CreateOrderRequest request)
        {
            if (request == null) return (null, "Неверные данные запроса");

            string? deliveryAddress = null;
            if (request.DeliveryType == "Pickup")
            {
                if (request.PickupPointId == null) return (null, "Пожалуйста, выберите пункт самовывоза");
                var pickupPointExists = await _context.PickupPoints.AnyAsync(p => p.Id == request.PickupPointId);
                if (!pickupPointExists) return (null, "Выбранный пункт самовывоза не найден");
            }
            else if (request.DeliveryType == "Delivery")
            {
                if (!string.IsNullOrWhiteSpace(request.DeliveryAddress))
                {
                    deliveryAddress = request.DeliveryAddress;
                }
                else
                {
                    var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
                    if (user == null || string.IsNullOrWhiteSpace(user.DeliveryAddress))
                    {
                        return (null, "Пожалуйста, укажите адрес доставки (в профиле нет адреса)");
                    }
                    deliveryAddress = user.DeliveryAddress;
                }
            }
            else
            {
                return (null, "Неверный тип доставки");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var cartItems = await _context.CartItems
                    .Where(ci => ci.UserId == userId)
                    .Include(ci => ci.ProductVariant)
                        .ThenInclude(pv => pv.Product)
                    .ToListAsync();

                if (!cartItems.Any())
                {
                    return (null, "Корзина пуста");
                }

                foreach (var ci in cartItems)
                {
                    if (ci.ProductVariant == null || ci.ProductVariant.Product == null || !ci.ProductVariant.Product.IsAvailable)
                    {
                        return (null, $"Товар '{ci.ProductVariant?.Product?.Name ?? "Неизвестно"}' недоступен");
                    }
                    if (ci.Quantity > ci.ProductVariant.QuantityInStock)
                    {
                        return (null, $"Недостаточно товара '{ci.ProductVariant.Product.Name}' на складе (доступно: {ci.ProductVariant.QuantityInStock})");
                    }
                }

                var totalPrice = cartItems.Sum(ci => ci.Quantity * ci.ProductVariant.Product.Price);

                var order = new Orders
                {
                    UserId = userId,
                    CreatedAt = DateTime.UtcNow,
                    Status = "Оформлен",
                    DeliveryType = request.DeliveryType,
                    DeliveryAddress = deliveryAddress,
                    PickupPointId = request.DeliveryType == "Pickup" ? request.PickupPointId : null,
                    TotalPrice = totalPrice
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                foreach (var ci in cartItems)
                {
                    var orderItem = new OrderItems
                    {
                        OrderId = order.Id,
                        ProductVariantId = ci.ProductVariantId,
                        Quantity = ci.Quantity,
                        UnitPrice = ci.ProductVariant.Product.Price
                    };
                    _context.OrderItems.Add(orderItem);

                    ci.ProductVariant.QuantityInStock -= ci.Quantity;
                }

                _context.CartItems.RemoveRange(cartItems);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var orderResponse = await GetOrderByIdInternalAsync(order.Id);
                return (orderResponse, null);
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<List<OrderDtos.OrderResponse>> GetMyOrdersAsync(int userId)
        {
            return await _context.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => new OrderDtos.OrderResponse(
                    o.Id,
                    o.UserId,
                    o.User.Login,
                    o.CreatedAt,
                    o.Status,
                    o.DeliveryType,
                    o.PickupPointId,
                    o.PickupPoint != null ? o.PickupPoint.Address : null,
                    o.DeliveryAddress,
                    o.TotalPrice,
                    o.OrderItems.Select(oi => new OrderDtos.OrderItemResponse(
                        oi.Id,
                        oi.ProductVariant.ProductId,
                        oi.ProductVariant.Product.Name,
                        oi.ProductVariantId,
                        oi.ProductVariant.SizeOrPackage,
                        oi.Quantity,
                        oi.UnitPrice,
                        oi.Quantity * oi.UnitPrice
                    )).ToList()
                ))
                .ToListAsync();
        }

        public async Task<List<OrderDtos.OrderResponse>> GetAllOrdersAsync(string? status)
        {
            var query = _context.Orders.AsQueryable();
            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(o => o.Status == status);
            }

            return await query
                .OrderByDescending(o => o.CreatedAt)
                .Select(o => new OrderDtos.OrderResponse(
                    o.Id,
                    o.UserId,
                    o.User.Login,
                    o.CreatedAt,
                    o.Status,
                    o.DeliveryType,
                    o.PickupPointId,
                    o.PickupPoint != null ? o.PickupPoint.Address : null,
                    o.DeliveryAddress,
                    o.TotalPrice,
                    o.OrderItems.Select(oi => new OrderDtos.OrderItemResponse(
                        oi.Id,
                        oi.ProductVariant.ProductId,
                        oi.ProductVariant.Product.Name,
                        oi.ProductVariantId,
                        oi.ProductVariant.SizeOrPackage,
                        oi.Quantity,
                        oi.UnitPrice,
                        oi.Quantity * oi.UnitPrice
                    )).ToList()
                ))
                .ToListAsync();
        }

        public async Task<(OrderDtos.OrderResponse? Data, string? Error, bool IsNotFound, bool IsForbidden)> GetOrderByIdWithAccessCheckAsync(int orderId, int currentUserId, string currentUserRole)
        {
            var order = await _context.Orders
                .Where(o => o.Id == orderId)
                .Select(o => new
                {
                    o.Id,
                    o.UserId,
                    UserLogin = o.User.Login,
                    o.CreatedAt,
                    o.Status,
                    o.DeliveryType,
                    o.PickupPointId,
                    PickupPointAddress = o.PickupPoint != null ? o.PickupPoint.Address : null,
                    o.DeliveryAddress,
                    o.TotalPrice,
                    Items = o.OrderItems.Select(oi => new OrderDtos.OrderItemResponse(
                        oi.Id,
                        oi.ProductVariant.ProductId,
                        oi.ProductVariant.Product.Name,
                        oi.ProductVariantId,
                        oi.ProductVariant.SizeOrPackage,
                        oi.Quantity,
                        oi.UnitPrice,
                        oi.Quantity * oi.UnitPrice
                    )).ToList()
                })
                .FirstOrDefaultAsync();

            if (order == null)
            {
                return (null, "Заказ не найден", true, false);
            }

            bool isAdminOrManager = currentUserRole == "Admin" || currentUserRole == "Manager";
            if (order.UserId != currentUserId && !isAdminOrManager)
            {
                return (null, "Доступ запрещен", false, true);
            }

            var response = new OrderDtos.OrderResponse(
                order.Id,
                order.UserId,
                order.UserLogin,
                order.CreatedAt,
                order.Status,
                order.DeliveryType,
                order.PickupPointId,
                order.PickupPointAddress,
                order.DeliveryAddress,
                order.TotalPrice,
                order.Items
            );

            return (response, null, false, false);
        }

        public async Task<string?> CancelOrderAsync(int orderId, int userId)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var order = await _context.Orders
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.ProductVariant)
                    .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

                if (order == null)
                {
                    return "Заказ не найден";
                }

                if (order.Status != "Оформлен")
                {
                    return "Отменить можно только заказ в статусе 'Оформлен'";
                }

                order.Status = "Отменён";

                foreach (var item in order.OrderItems)
                {
                    if (item.ProductVariant != null)
                    {
                        item.ProductVariant.QuantityInStock += item.Quantity;
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return null;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<string?> UpdateStatusAsync(int orderId, string newStatus)
        {
            string[] allowedStatuses = ["Оформлен", "В обработке", "Передан в доставку", "Готов к выдаче", "Получен", "Отменён"];
            if (!allowedStatuses.Contains(newStatus))
            {
                return "Неверный статус заказа";
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var order = await _context.Orders
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.ProductVariant)
                    .FirstOrDefaultAsync(o => o.Id == orderId);

                if (order == null)
                {
                    return "Заказ не найден";
                }

                if (order.Status == "Получен" || order.Status == "Отменён")
                {
                    return "Нельзя изменить статус уже полученного или отмененного заказа";
                }

                bool wasCancelled = order.Status == "Отменён";
                bool becomingCancelled = newStatus == "Отменён";

                order.Status = newStatus;

                if (!wasCancelled && becomingCancelled)
                {
                    foreach (var item in order.OrderItems)
                    {
                        if (item.ProductVariant != null)
                        {
                            item.ProductVariant.QuantityInStock += item.Quantity;
                        }
                    }
                }
                else if (wasCancelled && !becomingCancelled)
                {
                    foreach (var item in order.OrderItems)
                    {
                        if (item.ProductVariant != null)
                        {
                            if (item.Quantity > item.ProductVariant.QuantityInStock)
                            {
                                return "Недостаточно товара на складе для возобновления заказа";
                            }
                            item.ProductVariant.QuantityInStock -= item.Quantity;
                        }
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return null;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task<OrderDtos.OrderResponse?> GetOrderByIdInternalAsync(int orderId)
        {
            return await _context.Orders
                .Where(o => o.Id == orderId)
                .Select(o => new OrderDtos.OrderResponse(
                    o.Id,
                    o.UserId,
                    o.User.Login,
                    o.CreatedAt,
                    o.Status,
                    o.DeliveryType,
                    o.PickupPointId,
                    o.PickupPoint != null ? o.PickupPoint.Address : null,
                    o.DeliveryAddress,
                    o.TotalPrice,
                    o.OrderItems.Select(oi => new OrderDtos.OrderItemResponse(
                        oi.Id,
                        oi.ProductVariant.ProductId,
                        oi.ProductVariant.Product.Name,
                        oi.ProductVariantId,
                        oi.ProductVariant.SizeOrPackage,
                        oi.Quantity,
                        oi.UnitPrice,
                        oi.Quantity * oi.UnitPrice
                    )).ToList()
                ))
                .FirstOrDefaultAsync();
        }
    }
}
