using BlogAppBackend.DTOs;

namespace BlogAppBackend.Services;

public interface IBlogPostService
{
    Task<PaginatedResponseDto<BlogPostDto>> GetAllBlogsAsync(int page, int limit, int? categoryFilter, int? authorFilter, string statusFilter);
    Task<BlogPostDto?> GetBlogByIdAsync(int blogPostId, string? userRole, int? userId);
    Task<BlogPostDto> CreateBlogPostAsync(CreateBlogPostDto blogDto, int authorId);
    Task<BlogPostDto> UpdateBlogPostAsync(int blogPostId, UpdateBlogPostDto blogDto, string userRole, int userId);
    Task DeleteBlogPostAsync(int blogPostId, string userRole, int userId);
    Task<PaginatedResponseDto<BlogPostDto>> GetUserBlogsAsync(int userId, int page, int limit);
    Task<PaginatedResponseDto<BlogPostDto>> SearchBlogsAsync(string searchTerm, int page, int limit);
}