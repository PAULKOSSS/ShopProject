using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopApi.DTO;
using ShopApi.Services;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace ShopApi.Controllers
{
    [ApiController]
    [Route("api/reviews")]
    public class ReviewsController : ControllerBase
    {
        private readonly ReviewService _reviewService;
        private int UserId => int.Parse((User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub))!);
        private string UserRole => User.FindFirstValue(ClaimTypes.Role) ?? "";

        public ReviewsController(ReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        [HttpGet("product/{productId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetProductReviews(int productId)
        {
            var reviews = await _reviewService.GetProductReviewsAsync(productId);
            return Ok(reviews);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> CreateReview([FromBody] ReviewDtos.CreateReviewRequest request)
        {
            var (data, error) = await _reviewService.CreateReviewAsync(UserId, request);
            if (error != null) return BadRequest(new { Error = error });
            return Ok(data);
        }

        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteReview(int id)
        {
            var (error, isNotFound, isForbidden) = await _reviewService.DeleteReviewAsync(id, UserId, UserRole);
            if (isNotFound) return NotFound(new { Error = error ?? "Отзыв не найден" });
            if (isForbidden) return Forbid();
            if (error != null) return BadRequest(new { Error = error });
            return Ok();
        }
    }
}
