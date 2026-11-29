using Microsoft.EntityFrameworkCore;
using ShopApi.DTO;
using ShopApi.Models;

namespace ShopApi.Services
{
    public class ReviewService
    {
        private readonly ISRPO_PR4Context _context;

        public ReviewService(ISRPO_PR4Context context)
        {
            _context = context;
        }

        public async Task<List<ReviewDtos.ReviewResponse>> GetProductReviewsAsync(int productId)
        {
            return await _context.Reviews
                .Where(r => r.ProductId == productId)
                .OrderByDescending(r => r.CreatedAt)
                .Select(r => new ReviewDtos.ReviewResponse(
                    r.Id,
                    r.ProductId,
                    r.UserId,
                    r.User.Login,
                    r.Rating,
                    r.Comment,
                    r.CreatedAt
                ))
                .ToListAsync();
        }

        public async Task<(ReviewDtos.ReviewResponse? Data, string? Error)> CreateReviewAsync(int userId, ReviewDtos.CreateReviewRequest request)
        {
            if (request == null) return (null, "Неверные данные запроса.");

            if (request.Rating < 1 || request.Rating > 5)
            {
                return (null, "Рейтинг должен быть от 1 до 5.");
            }

            var product = await _context.Products.FindAsync(request.ProductId);
            if (product == null)
            {
                return (null, "Товар не найден.");
            }

            var existingReview = await _context.Reviews
                .AnyAsync(r => r.UserId == userId && r.ProductId == request.ProductId);
            if (existingReview)
            {
                return (null, "Вы уже оставили отзыв на этот товар.");
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var review = new Reviews
                {
                    UserId = userId,
                    ProductId = request.ProductId,
                    Rating = request.Rating,
                    Comment = request.Comment,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Reviews.Add(review);
                await _context.SaveChangesAsync();

                var ratings = await _context.Reviews
                    .Where(r => r.ProductId == request.ProductId)
                    .Select(r => r.Rating)
                    .ToListAsync();

                product.AverageRating = ratings.Any() ? Math.Round((decimal)ratings.Average(), 2) : 0m;
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                var userLogin = await _context.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.Login)
                    .FirstOrDefaultAsync() ?? "";

                var response = new ReviewDtos.ReviewResponse(
                    review.Id,
                    review.ProductId,
                    review.UserId,
                    userLogin,
                    review.Rating,
                    review.Comment,
                    review.CreatedAt
                );

                return (response, null);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<(string? Error, bool IsNotFound, bool IsForbidden)> DeleteReviewAsync(int reviewId, int currentUserId, string currentUserRole)
        {
            var review = await _context.Reviews
                .Include(r => r.Product)
                .FirstOrDefaultAsync(r => r.Id == reviewId);

            if (review == null)
            {
                return ("Отзыв не найден.", true, false);
            }

            bool isAdminOrManager = currentUserRole == "Admin" || currentUserRole == "Manager";
            if (review.UserId != currentUserId && !isAdminOrManager)
            {
                return ("Доступ запрещен.", false, true);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                int productId = review.ProductId;
                _context.Reviews.Remove(review);
                await _context.SaveChangesAsync();

                var ratings = await _context.Reviews
                    .Where(r => r.ProductId == productId)
                    .Select(r => r.Rating)
                    .ToListAsync();

                var product = await _context.Products.FindAsync(productId);
                if (product != null)
                {
                    product.AverageRating = ratings.Any() ? Math.Round((decimal)ratings.Average(), 2) : 0m;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return (null, false, false);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}
