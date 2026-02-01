using BlogAppBackend.DTOs;

namespace BlogAppBackend.Services;

public interface IUserService
{
    Task<PaginatedResponseDto<UserDto>> GetAllUsersAsync(int page, int limit);
    Task UpdateUserRoleAsync(int userId, int roleId);
    Task DeactivateUserAsync(int userId);
    Task ActivateUserAsync(int userId);
}