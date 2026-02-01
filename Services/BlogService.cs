using BlogAppBackend.DTOs;
using BlogAppBackend.Models;
using Dapper;
using System.Data;

namespace BlogAppBackend.Services;

public class BlogService : IBlogService
{
    private readonly IDbConnection _dbConnection;

    public BlogService(IDbConnection dbConnection)
    {
        _dbConnection = dbConnection;
    }

    public async Task<PaginatedResponseDto<BlogPostDto>> GetBlogsAsync(
        int page,
        int limit,
        int? categoryId = null,
        int? authorId = null,
        string? search = null)
    {
        var whereClauses = new List<string> { "b.IsDeleted = 0" };

        if (categoryId.HasValue)
            whereClauses.Add("b.CategoryId = @CategoryId");

        if (authorId.HasValue)
            whereClauses.Add("b.AuthorId = @AuthorId");

        if (!string.IsNullOrWhiteSpace(search))
            whereClauses.Add("(b.Title LIKE @Search OR b.Content LIKE @Search)");

        string whereSql = "WHERE " + string.Join(" AND ", whereClauses);

        var sql = $@"
            SELECT 
                b.BlogPostId AS BlogPostId,
                b.Title,
                b.Content,
                b.Status,
                b.CreatedAt,
                b.UpdatedAt,
                c.CategoryId,
                c.CategoryName,
                u.UserId AS AuthorId,
                u.FullName AS AuthorName,
                (SELECT COUNT(*) FROM Comments WHERE BlogPostId = b.BlogPostId) AS CommentCount
            FROM BlogPosts b
            INNER JOIN Categories c ON b.CategoryId = c.CategoryId
            INNER JOIN Users u ON b.AuthorId = u.UserId
            {whereSql}";

        // Count total records
        var countSql = $"SELECT COUNT(*) FROM ({sql}) AS t";
        var totalCount = await _dbConnection.ExecuteScalarAsync<int>(countSql, new
        {
            CategoryId = categoryId,
            AuthorId = authorId,
            Search = $"%{search}%"
        });

        // Add pagination
        sql += " ORDER BY b.CreatedAt DESC OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY";

        var blogs = await _dbConnection.QueryAsync<BlogPostDto>(sql, new
        {
            CategoryId = categoryId,
            AuthorId = authorId,
            Search = $"%{search}%",
            Offset = (page - 1) * limit,
            Limit = limit
        });

        return new PaginatedResponseDto<BlogPostDto>
        {
            Data = blogs.ToList(),
            Page = page,
            Limit = limit,
            TotalCount = totalCount
        };
    }

    public async Task<BlogPostDto> GetBlogByIdAsync(int id)
    {
        var sql = @"
            SELECT 
                b.BlogPostId AS BlogPostId,
                b.Title,
                b.Content,
                b.Status,
                b.CreatedAt,
                b.UpdatedAt,
                c.CategoryId,
                c.CategoryName,
                u.UserId AS AuthorId,
                u.FullName AS AuthorName,
                (SELECT COUNT(*) FROM Comments WHERE BlogPostId = b.BlogPostId) AS CommentCount
            FROM BlogPosts b
            INNER JOIN Categories c ON b.CategoryId = c.CategoryId
            INNER JOIN Users u ON b.AuthorId = u.UserId
            WHERE b.BlogPostId = @Id";

        var blog = await _dbConnection.QueryFirstOrDefaultAsync<BlogPostDto>(sql, new { Id = id });

        if (blog == null)
            throw new KeyNotFoundException("Blog not found");

        return blog;
    }

    public async Task<int> CreateBlogPostDtoAsync(BlogPostDto blog)
    {
        var sql = @"
            INSERT INTO BlogPosts (Title, Content, CategoryId, AuthorId, Status, CreatedAt, UpdatedAt)
            VALUES (@Title, @Content, @CategoryId, @AuthorId, @Status, GETUTCDATE(), GETUTCDATE());
            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        var id = await _dbConnection.ExecuteScalarAsync<int>(sql, blog);
        return id;
    }

    public async Task UpdateBlogPostDtoAsync(int id, BlogPostDto blog)
    {
        var sql = @"
            UPDATE BlogPosts
            SET Title = @Title,
                Content = @Content,
                CategoryId = @CategoryId,
                Status = @Status,
                UpdatedAt = GETUTCDATE()
            WHERE BlogPostId = @Id";

        var affectedRows = await _dbConnection.ExecuteAsync(sql, new { blog.Title, blog.Content, blog.CategoryId, blog.Status, Id = id });

        if (affectedRows == 0)
            throw new KeyNotFoundException("Blog not found");
    }

    public async Task DeleteBlogAsync(int id)
    {
        var sql = "UPDATE BlogPosts SET IsDeleted = 1 WHERE BlogPostId = @Id";
        var affectedRows = await _dbConnection.ExecuteAsync(sql, new { Id = id });

        if (affectedRows == 0)
            throw new KeyNotFoundException("Blog not found");
    }

    Task<PaginatedResponse<BlogPostDto>> IBlogService.GetBlogsAsync(int page, int pageSize, int? categoryId, int? authorId, string? search)
    {
        throw new NotImplementedException();
    }
}
