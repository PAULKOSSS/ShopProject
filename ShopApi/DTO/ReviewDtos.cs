namespace ShopApi.DTO
{
    public class ReviewDtos
    {
        public record CreateReviewRequest(int ProductId, int Rating, string? Comment);
        public record ReviewResponse(int Id, int ProductId, int UserId, string UserLogin, int Rating, string? Comment, DateTime CreatedAt);
    }
}
