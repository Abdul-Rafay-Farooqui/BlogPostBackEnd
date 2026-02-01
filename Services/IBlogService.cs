using BlogAppBackend.DTOs;

public interface IBlogService
{
    Task<PaginatedResponse<BlogPostDto>> GetBlogsAsync(
        int page,
        int pageSize,
        int? categoryId,
        int? authorId,
        string? search
    );
}
