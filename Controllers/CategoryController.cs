using BlogAppBackend.DTOs;
using BlogAppBackend.Middleware;
using BlogAppBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace BlogAppBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoryController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoryController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    /// <summary>
    /// Get all categories
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<CategoryDto>>> GetAllCategories()
    {
        try
        {
            var result = await _categoryService.GetAllCategoriesAsync();
            return Ok(result);
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error fetching categories" });
        }
    }

    /// <summary>
    /// Get single category by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<CategoryDto>> GetCategoryById(int id)
    {
        try
        {
            var result = await _categoryService.GetCategoryByIdAsync(id);

            if (result == null)
            {
                return NotFound(new { message = "Category not found" });
            }

            return Ok(result);
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error fetching category" });
        }
    }

    /// <summary>
    /// Create new category
    /// </summary>
    [HttpPost]
    [Authorize("Admin")]
    public async Task<ActionResult<CategoryDto>> CreateCategory([FromBody] CreateCategoryDto categoryDto)
    {
        try
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(categoryDto.CategoryName))
            {
                return BadRequest(new { message = "Category name is required" });
            }

            var result = await _categoryService.CreateCategoryAsync(categoryDto);
            return CreatedAtAction(nameof(GetCategoryById), new { id = result.CategoryId }, 
                new { message = "Category created successfully", category = result });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error creating category" });
        }
    }

    /// <summary>
    /// Update category
    /// </summary>
    [HttpPut("{id}")]
    [Authorize("Admin")]
    public async Task<ActionResult<CategoryDto>> UpdateCategory(int id, [FromBody] UpdateCategoryDto categoryDto)
    {
        try
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(categoryDto.CategoryName))
            {
                return BadRequest(new { message = "Category name is required" });
            }

            var result = await _categoryService.UpdateCategoryAsync(id, categoryDto);
            return Ok(new { message = "Category updated successfully", category = result });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error updating category" });
        }
    }

    /// <summary>
    /// Delete category
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize("Admin")]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        try
        {
            await _categoryService.DeleteCategoryAsync(id);
            return Ok(new { message = "Category deleted successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error deleting category" });
        }
    }
}