using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopApi.Services;
using ShopApi.DTO;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace ShopApi.Controllers
{
    [ApiController]
    [Route("api/orders")]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private readonly OrderService _orderService;
        private int UserId => int.Parse((User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub))!);
        private string UserRole => User.FindFirstValue(ClaimTypes.Role) ?? "";

        public OrdersController(OrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder([FromBody] OrderDtos.CreateOrderRequest request)
        {
            var (data, error) = await _orderService.CreateOrderAsync(UserId, request);
            if (error != null) return BadRequest(new { Error = error });
            return Ok(data);
        }

        [HttpGet("my")]
        public async Task<IActionResult> GetMyOrders()
        {
            var orders = await _orderService.GetMyOrdersAsync(UserId);
            return Ok(orders);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetOrderById(int id)
        {
            var (data, error, isNotFound, isForbidden) = await _orderService.GetOrderByIdWithAccessCheckAsync(id, UserId, UserRole);
            if (isNotFound) return NotFound(new { Error = error });
            if (isForbidden) return Forbid();
            if (error != null) return BadRequest(new { Error = error });
            return Ok(data);
        }

        [HttpPatch("{id}/cancel")]
        public async Task<IActionResult> CancelOrder(int id)
        {
            var error = await _orderService.CancelOrderAsync(id, UserId);
            if (error != null) return BadRequest(new { Error = error });
            return Ok();
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> GetAllOrders([FromQuery] string? status)
        {
            var orders = await _orderService.GetAllOrdersAsync(status);
            return Ok(orders);
        }

        [HttpPatch("{id}/status")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] OrderDtos.UpdateOrderStatusRequest request)
        {
            if (request == null) return BadRequest(new { Error = "Неверные данные запроса" });
            var error = await _orderService.UpdateStatusAsync(id, request.Status);
            if (error != null) return BadRequest(new { Error = error });
            return Ok();
        }
    }
}
