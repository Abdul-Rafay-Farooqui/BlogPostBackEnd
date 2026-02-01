using BlogAppBackend.DTOs;
using BlogAppBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace BlogAppBackend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    /// <summary>
    /// Register a new user
    /// </summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] CreateUserDto userDto)
    {
        try
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(userDto.Username) || userDto.Username.Length < 3)
            {
                return BadRequest(new { message = "Username must be at least 3 characters" });
            }

            if (string.IsNullOrWhiteSpace(userDto.Email) || !userDto.Email.Contains("@"))
            {
                return BadRequest(new { message = "Please provide a valid email" });
            }

            if (string.IsNullOrWhiteSpace(userDto.Password) || userDto.Password.Length < 6)
            {
                return BadRequest(new { message = "Password must be at least 6 characters" });
            }

            var result = await _authService.RegisterAsync(userDto);
            return CreatedAtAction(nameof(Register), new { message = "User registered successfully" }, result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error registering user" });
        }
    }

    /// <summary>
    /// Login user
    /// </summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto loginDto)
    {
        try
        {
            // Validate input
            if (string.IsNullOrWhiteSpace(loginDto.Email) || !loginDto.Email.Contains("@"))
            {
                return BadRequest(new { message = "Please provide a valid email" });
            }

            if (string.IsNullOrWhiteSpace(loginDto.Password))
            {
                return BadRequest(new { message = "Password is required" });
            }

            var result = await _authService.LoginAsync(loginDto);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error logging in" });
        }
    }

    /// <summary>
    /// Get current user profile
    /// </summary>
    [HttpGet("profile")]
    [BlogAppBackend.Middleware.Authorize]
    public async Task<ActionResult<UserDto>> GetProfile()
    {
        try
        {
            var user = (dynamic)HttpContext.Items["User"]!;
            var result = await _authService.GetUserProfileAsync(user.Id);

            if (result == null)
            {
                return NotFound(new { message = "User not found" });
            }

            return Ok(result);
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "Error fetching profile" });
        }
    }
}