using BlogAppBackend.DTOs;
using BlogAppBackend.Models;
using Dapper;
using System.Data;

namespace BlogAppBackend.Services;

public class BlogPostService : IBlogPostService
{
    private readonly IDbConnection _dbConnection;

    public BlogPostService(IDbConnection dbConnection)
    {
        _dbConnection = dbConnection;
    }

    public async Task<PaginatedResponseDto<BlogPostDto>> GetAllBlogsAsync(int page, int limit, int? categoryFilter, int? authorFilter, string statusFilter)
    {
        var sql = @"
            SELECT bp.*, u.Username AS AuthorName, c.CategoryName,
                   (SELECT COUNT(*) FROM Comments WHERE BlogPostId = bp.BlogPostId) AS CommentCount
            FROM BlogPosts bp
            INNER JOIN Users u ON bp.AuthorId = u.UserId
            INNER JOIN Categories c ON bp.CategoryId = c.CategoryId
            WHERE bp.Status = @StatusFilter";

        var parameters = new DynamicParameters();
        parameters.Add("StatusFilter", statusFilter);

        if (categoryFilter.HasValue)
        {
            sql += " AND bp.CategoryId = @CategoryFilter";
            parameters.Add("CategoryFilter", categoryFilter.Value);
        }

        if (authorFilter.HasValue)
        {
            sql += " AND bp.AuthorId = @AuthorFilter";
            parameters.Add("AuthorFilter", authorFilter.Value);
        }

        // Count query
        var countSql = $"SELECT COUNT(*) FROM ({sql}) AS t";
        var totalCount = await _dbConnection.ExecuteScalarAsync<int>(countSql, parameters);

        // Pagination
        sql += " ORDER BY bp.CreatedAt DESC OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY";
        parameters.Add("Offset", (page - 1) * limit);
        parameters.Add("Limit", limit);

        var blogs = await _dbConnection.QueryAsync<BlogPostDto>(sql, parameters);

        return new PaginatedResponseDto<BlogPostDto>
        {
            Data = blogs.ToList(),
            Page = page,
            Limit = limit,
            TotalCount = totalCount
        };
    }

    public async Task<BlogPostDto?> GetBlogByIdAsync(int blogPostId, string? userRole, int? userId)
    {
        var sql = @"
            SELECT bp.*, u.Username AS AuthorName, c.CategoryName,
                   (SELECT COUNT(*) FROM Comments WHERE BlogPostId = bp.BlogPostId) AS CommentCount
            FROM BlogPosts bp
            INNER JOIN Users u ON bp.AuthorId = u.UserId
            INNER JOIN Categories c ON bp.CategoryId = c.CategoryId
            WHERE bp.BlogPostId = @BlogPostId";

        var blog = await _dbConnection.QueryFirstOrDefaultAsync<BlogPostDto>(sql, new { BlogPostId = blogPostId });

        if (blog == null) return null;

        // Check if user has permission to view unpublished posts
        if (blog.Status != "Published" && userRole != "Admin" && userId != blog.AuthorId)
        {
            throw new UnauthorizedAccessException("Access denied");
        }

        return blog;
    }

    public async Task<BlogPostDto> CreateBlogPostAsync(CreateBlogPostDto blogDto, int authorId)
    {
        // Check if category exists
        var categoryExists = await _dbConnection.ExecuteScalarAsync<bool>(
            "SELECT COUNT(1) FROM Categories WHERE CategoryId = @CategoryId", new { blogDto.CategoryId });
        
        if (!categoryExists)
        {
            throw new ArgumentException($"Category with ID {blogDto.CategoryId} does not exist.");
        }

        var insertSql = @"
            INSERT INTO BlogPosts (Title, Content, AuthorId, CategoryId, Status, CreatedAt, UpdatedAt)
            VALUES (@Title, @Content, @AuthorId, @CategoryId, @Status, @CreatedAt, @UpdatedAt);
            SELECT CAST(SCOPE_IDENTITY() as int);";

        var now = DateTime.UtcNow;
        var blogParams = new
        {
            blogDto.Title,
            blogDto.Content,
            AuthorId = authorId,
            blogDto.CategoryId,
            Status = blogDto.Status ?? "Draft",
            CreatedAt = now,
            UpdatedAt = now
        };

        var blogId = await _dbConnection.ExecuteScalarAsync<int>(insertSql, blogParams);
        return await GetBlogByIdAsync(blogId, "Admin", authorId) ?? throw new Exception("Error creating blog post");
    }

    public async Task<BlogPostDto> UpdateBlogPostAsync(int blogPostId, UpdateBlogPostDto blogDto, string userRole, int userId)
    {
        var checkSql = "SELECT AuthorId FROM BlogPosts WHERE BlogPostId = @BlogPostId";
        var authorId = await _dbConnection.ExecuteScalarAsync<int?>(checkSql, new { BlogPostId = blogPostId });

        if (!authorId.HasValue)
        {
            throw new KeyNotFoundException("Blog post not found");
        }

        if (userRole != "Admin" && authorId.Value != userId)
        {
            throw new UnauthorizedAccessException("You can only edit your own blog posts");
        }

        var updateSql = @"
            UPDATE BlogPosts 
            SET Title = @Title, Content = @Content, CategoryId = @CategoryId, Status = @Status, UpdatedAt = @UpdatedAt
            WHERE BlogPostId = @BlogPostId";

        await _dbConnection.ExecuteAsync(updateSql, new
        {
            blogDto.Title,
            blogDto.Content,
            blogDto.CategoryId,
            blogDto.Status,
            UpdatedAt = DateTime.UtcNow,
            BlogPostId = blogPostId
        });

        return await GetBlogByIdAsync(blogPostId, userRole, userId) ?? throw new Exception("Error updating blog post");
    }

    public async Task DeleteBlogPostAsync(int blogPostId, string userRole, int userId)
    {
        var checkSql = "SELECT AuthorId FROM BlogPosts WHERE BlogPostId = @BlogPostId";
        var authorId = await _dbConnection.ExecuteScalarAsync<int?>(checkSql, new { BlogPostId = blogPostId });

        if (!authorId.HasValue)
        {
            throw new KeyNotFoundException("Blog post not found");
        }

        if (userRole != "Admin" && authorId.Value != userId)
        {
            throw new UnauthorizedAccessException("You can only delete your own blog posts");
        }

        await _dbConnection.ExecuteAsync("DELETE FROM BlogPosts WHERE BlogPostId = @BlogPostId", new { BlogPostId = blogPostId });
    }

    public async Task<PaginatedResponseDto<BlogPostDto>> GetUserBlogsAsync(int userId, int page, int limit)
    {
        var sql = @"
            SELECT bp.*, u.Username AS AuthorName, c.CategoryName,
                   (SELECT COUNT(*) FROM Comments WHERE BlogPostId = bp.BlogPostId) AS CommentCount
            FROM BlogPosts bp
            INNER JOIN Users u ON bp.AuthorId = u.UserId
            INNER JOIN Categories c ON bp.CategoryId = c.CategoryId
            WHERE bp.AuthorId = @UserId";

        var countSql = $"SELECT COUNT(*) FROM ({sql}) AS t";
        var totalCount = await _dbConnection.ExecuteScalarAsync<int>(countSql, new { UserId = userId });

        sql += " ORDER BY bp.CreatedAt DESC OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY";
        var blogs = await _dbConnection.QueryAsync<BlogPostDto>(sql, new { UserId = userId, Offset = (page - 1) * limit, Limit = limit });

        return new PaginatedResponseDto<BlogPostDto>
        {
            Data = blogs.ToList(),
            Page = page,
            Limit = limit,
            TotalCount = totalCount
        };
    }

    public async Task<PaginatedResponseDto<BlogPostDto>> SearchBlogsAsync(string searchTerm, int page, int limit)
    {
        var sql = @"
            SELECT bp.*, u.Username AS AuthorName, c.CategoryName,
                   (SELECT COUNT(*) FROM Comments WHERE BlogPostId = bp.BlogPostId) AS CommentCount
            FROM BlogPosts bp
            INNER JOIN Users u ON bp.AuthorId = u.UserId
            INNER JOIN Categories c ON bp.CategoryId = c.CategoryId
            WHERE bp.Status = 'Published' AND (bp.Title LIKE @Search OR bp.Content LIKE @Search)";

        var searchParam = $"%{searchTerm}%";
        var countSql = $"SELECT COUNT(*) FROM ({sql}) AS t";
        var totalCount = await _dbConnection.ExecuteScalarAsync<int>(countSql, new { Search = searchParam });

        sql += " ORDER BY bp.CreatedAt DESC OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY";
        var blogs = await _dbConnection.QueryAsync<BlogPostDto>(sql, new { Search = searchParam, Offset = (page - 1) * limit, Limit = limit });

        return new PaginatedResponseDto<BlogPostDto>
        {
            Data = blogs.ToList(),
            Page = page,
            Limit = limit,
            TotalCount = totalCount
        };
    }
}