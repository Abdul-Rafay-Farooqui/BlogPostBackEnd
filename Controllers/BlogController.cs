using BlogAppBackend.DTOs;
using BlogAppBackend.Middleware;
using BlogAppBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace BlogAppBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BlogController : ControllerBase
{
    private readonly IBlogPostService _blogPostService;

    public BlogController(IBlogPostService blogPostService)
    {
        _blogPostService = blogPostService;
    }

    /// <summary>
    /// Get all blog posts with pagination, filtering by category/author, and optional status
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<PaginatedResponseDto<BlogPostDto>>> GetAllBlogs(
        [FromQuery] int page = 1,
        [FromQuery] int limit = 10,
        [FromQuery] int? category = null,
        [FromQuery] int? author = null,
        [FromQuery] string status = "Published")
    {
        try
        {
            var result = await _blogPostService.GetAllBlogsAsync(page, limit, category, author, status);
            return Ok(result); // Return full paginated response (Data + Page info)
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GetAllBlogs Error: {ex.Message}");
            return StatusCode(500, new { message = "Error fetching blog posts" });
        }
    }

    /// <summary>
    /// Search blog posts by query string
    /// </summary>
    [HttpGet("search")]
    public async Task<ActionResult<PaginatedResponseDto<BlogPostDto>>> SearchBlogs(
        [FromQuery] string q,
        [FromQuery] int page = 1,
        [FromQuery] int limit = 10)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest(new { message = "Search query is required" });

        try
        {
            var result = await _blogPostService.SearchBlogsAsync(q, page, limit);
            return Ok(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"SearchBlogs Error: {ex.Message}");
            return StatusCode(500, new { message = "Error searching blog posts" });
        }
    }

    /// <summary>
    /// Get single blog post by ID
    /// </summary>
    [HttpGet("{id}")]
    [Authorize]
    public async Task<ActionResult<BlogPostDto>> GetBlogById(int id)
    {
        try
        {
            var user = (dynamic)HttpContext.Items["User"]!;
            var result = await _blogPostService.GetBlogByIdAsync(id, user.Role, user.Id);

            if (result == null)
                return NotFound(new { message = "Blog post not found" });

            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GetBlogById Error: {ex.Message}");
            return StatusCode(500, new { message = "Error fetching blog post" });
        }
    }

    /// <summary>
    /// Get current user's blog posts
    /// </summary>
    [HttpGet("user/my-blogs")]
    [Authorize]
    public async Task<ActionResult<PaginatedResponseDto<BlogPostDto>>> GetUserBlogs(
        [FromQuery] int page = 1,
        [FromQuery] int limit = 10)
    {
        try
        {
            var user = (dynamic)HttpContext.Items["User"]!;
            var result = await _blogPostService.GetUserBlogsAsync(user.Id, page, limit);
            return Ok(result);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"GetUserBlogs Error: {ex.Message}");
            return StatusCode(500, new { message = "Error fetching user blog posts" });
        }
    }

    /// <summary>
    /// Create new blog post
    /// </summary>
    [HttpPost]
    [Authorize("Admin", "Author")]
    public async Task<ActionResult<BlogPostDto>> CreateBlog([FromBody] CreateBlogPostDto blogDto)
    {
        if (string.IsNullOrWhiteSpace(blogDto.Title))
            return BadRequest(new { message = "Title is required" });

        if (string.IsNullOrWhiteSpace(blogDto.Content))
            return BadRequest(new { message = "Content is required" });

        if (blogDto.CategoryId <= 0)
            return BadRequest(new { message = "Valid category ID is required" });

        try
        {
            var user = (dynamic)HttpContext.Items["User"]!;
            var result = await _blogPostService.CreateBlogPostAsync(blogDto, user.Id);

            return CreatedAtAction(nameof(GetBlogById), new { id = result.BlogPostId },
                new { message = "Blog post created successfully", blog = result });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"CreateBlog Error: {ex.Message}");
            return StatusCode(500, new { message = "Error creating blog post" });
        }
    }

    /// <summary>
    /// Update blog post
    /// </summary>
    [HttpPut("{id}")]
    [Authorize("Admin", "Author")]
    public async Task<ActionResult<BlogPostDto>> UpdateBlog(int id, [FromBody] UpdateBlogPostDto blogDto)
    {
        if (string.IsNullOrWhiteSpace(blogDto.Title))
            return BadRequest(new { message = "Title is required" });

        if (string.IsNullOrWhiteSpace(blogDto.Content))
            return BadRequest(new { message = "Content is required" });

        if (blogDto.CategoryId <= 0)
            return BadRequest(new { message = "Valid category ID is required" });

        try
        {
            var user = (dynamic)HttpContext.Items["User"]!;
            var result = await _blogPostService.UpdateBlogPostAsync(id, blogDto, user.Role, user.Id);
            return Ok(new { message = "Blog post updated successfully", blog = result });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"UpdateBlog Error: {ex.Message}");
            return StatusCode(500, new { message = "Error updating blog post" });
        }
    }

    /// <summary>
    /// Delete blog post
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize("Admin", "Author")]
    public async Task<IActionResult> DeleteBlog(int id)
    {
        try
        {
            var user = (dynamic)HttpContext.Items["User"]!;
            await _blogPostService.DeleteBlogPostAsync(id, user.Role, user.Id);
            return Ok(new { message = "Blog post deleted successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"DeleteBlog Error: {ex.Message}");
            return StatusCode(500, new { message = "Error deleting blog post" });
        }
    }
}
