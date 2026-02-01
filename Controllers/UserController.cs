using BlogAppBackend.DTOs;
using BlogAppBackend.Middleware;
using BlogAppBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace BlogAppBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService)
    {
        _userService = userService;
    }

    /// <summary>
    /// Get all users (Admin only)
    /// </summary>
    [HttpGet]
    [Authorize("Admin")]
    public async Task<ActionResult<PaginatedResponseDto<UserDto>>> GetAllUsers(
        [FromQuery] int page = 1,
        [FromQuery] int limit = 10)
    {
        try
        {
            var result = await _userService.GetAllUsersAsync(page, limit);
            return Ok(result.Data);
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error fetching users" });
        }
    }

    /// <summary>
    /// Update user role (Admin only)
    /// </summary>
    [HttpPut("{id}/role")]
    [Authorize("Admin")]
    public async Task<IActionResult> UpdateUserRole(int id, [FromBody] UpdateUserRoleDto dto)
    {
        try
        {
            if (dto.RoleId < 1 || dto.RoleId > 3)
            {
                return BadRequest(new { message = "Invalid role ID" });
            }

            await _userService.UpdateUserRoleAsync(id, dto.RoleId);
            return Ok(new { message = "User role updated successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error updating user role" });
        }
    }

    /// <summary>
    /// Deactivate user (Admin only)
    /// </summary>
    [HttpPut("{id}/deactivate")]
    [Authorize("Admin")]
    public async Task<IActionResult> DeactivateUser(int id)
    {
        try
        {
            await _userService.DeactivateUserAsync(id);
            return Ok(new { message = "User deactivated successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error deactivating user" });
        }
    }

    /// <summary>
    /// Activate user (Admin only)
    /// </summary>
    [HttpPut("{id}/activate")]
    [Authorize("Admin")]
    public async Task<IActionResult> ActivateUser(int id)
    {
        try
        {
            await _userService.ActivateUserAsync(id);
            return Ok(new { message = "User activated successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error activating user" });
        }
    }
}