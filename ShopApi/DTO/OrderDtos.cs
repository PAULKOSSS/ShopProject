namespace ShopApi.DTO
{
    public class OrderDtos
    {
        public record CreateOrderRequest(string DeliveryType, int? PickupPointId, string? DeliveryAddress);
        public record UpdateOrderStatusRequest(string Status);
        public record OrderItemResponse(int Id, int ProductId, string ProductName, int ProductVariantId, string SizeOrPackage, int Quantity, decimal UnitPrice, decimal TotalPrice);
        public record OrderResponse(int Id, int UserId, string UserLogin, DateTime OrderDate, string Status, string DeliveryType, int? PickupPointId, string? PickupPointAddress, string? DeliveryAddress, decimal TotalAmount, List<OrderItemResponse> Items);
    }
}
