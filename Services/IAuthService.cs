using BlogAppBackend.DTOs;

namespace BlogAppBackend.Services;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(CreateUserDto userDto);
    Task<AuthResponseDto> LoginAsync(LoginDto loginDto);
    Task<UserDto?> GetUserProfileAsync(int userId);
    string GenerateJwtToken(int userId, string email, string role);
}