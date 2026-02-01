using BlogAppBackend.DTOs;
using BlogAppBackend.Models;
using Dapper;
using System.Data;

namespace BlogAppBackend.Services;

public class CategoryService : ICategoryService
{
    private readonly IDbConnection _dbConnection;

    public CategoryService(IDbConnection dbConnection)
    {
        _dbConnection = dbConnection;
    }

    public async Task<List<CategoryDto>> GetAllCategoriesAsync()
    {
        var sql = @"
            SELECT c.*, (SELECT COUNT(*) FROM BlogPosts WHERE CategoryId = c.CategoryId) AS BlogCount
            FROM Categories c
            ORDER BY c.CategoryName";

        var categories = await _dbConnection.QueryAsync<CategoryDto>(sql);
        return categories.ToList();
    }

    public async Task<CategoryDto?> GetCategoryByIdAsync(int categoryId)
    {
        var sql = @"
            SELECT c.*, (SELECT COUNT(*) FROM BlogPosts WHERE CategoryId = c.CategoryId) AS BlogCount
            FROM Categories c
            WHERE c.CategoryId = @CategoryId";

        return await _dbConnection.QueryFirstOrDefaultAsync<CategoryDto>(sql, new { CategoryId = categoryId });
    }

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto categoryDto)
    {
        var sql = @"
            INSERT INTO Categories (CategoryName, Description, CreatedAt)
            VALUES (@CategoryName, @Description, @CreatedAt);
            SELECT CAST(SCOPE_IDENTITY() as int);";

        var categoryId = await _dbConnection.ExecuteScalarAsync<int>(sql, new
        {
            categoryDto.CategoryName,
            categoryDto.Description,
            CreatedAt = DateTime.UtcNow
        });

        return await GetCategoryByIdAsync(categoryId) ?? throw new Exception("Error creating category");
    }

    public async Task<CategoryDto> UpdateCategoryAsync(int categoryId, UpdateCategoryDto categoryDto)
    {
        var sql = "UPDATE Categories SET CategoryName = @CategoryName, Description = @Description WHERE CategoryId = @CategoryId";
        
        var affectedRows = await _dbConnection.ExecuteAsync(sql, new
        {
            categoryDto.CategoryName,
            categoryDto.Description,
            CategoryId = categoryId
        });

        if (affectedRows == 0)
        {
            throw new KeyNotFoundException("Category not found");
        }

        return await GetCategoryByIdAsync(categoryId) ?? throw new Exception("Error updating category");
    }

    public async Task DeleteCategoryAsync(int categoryId)
    {
        var affectedRows = await _dbConnection.ExecuteAsync("DELETE FROM Categories WHERE CategoryId = @CategoryId", new { CategoryId = categoryId });
        
        if (affectedRows == 0)
        {
            throw new KeyNotFoundException("Category not found");
        }
    }
}