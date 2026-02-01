using BlogAppBackend.DTOs;

namespace BlogAppBackend.Services;

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllCategoriesAsync();
    Task<CategoryDto?> GetCategoryByIdAsync(int categoryId);
    Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto categoryDto);
    Task<CategoryDto> UpdateCategoryAsync(int categoryId, UpdateCategoryDto categoryDto);
    Task DeleteCategoryAsync(int categoryId);
}