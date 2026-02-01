using BlogAppBackend.DTOs;
using BlogAppBackend.Models;
using Dapper;
using System.Data;

namespace BlogAppBackend.Services;

public class UserService : IUserService
{
    private readonly IDbConnection _dbConnection;

    public UserService(IDbConnection dbConnection)
    {
        _dbConnection = dbConnection;
    }

    public async Task<PaginatedResponseDto<UserDto>> GetAllUsersAsync(int page, int limit)
    {
        var sql = @"
            SELECT u.UserId AS Id, u.Username, u.Email, r.RoleName AS Role, u.CreatedAt
            FROM Users u
            INNER JOIN Roles r ON u.RoleId = r.RoleId
            WHERE u.IsActive = 1";

        var countSql = $"SELECT COUNT(*) FROM ({sql}) AS t";
        var totalCount = await _dbConnection.ExecuteScalarAsync<int>(countSql);

        sql += " ORDER BY u.CreatedAt DESC OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY";
        var users = await _dbConnection.QueryAsync<UserDto>(sql, new { Offset = (page - 1) * limit, Limit = limit });

        return new PaginatedResponseDto<UserDto>
        {
            Data = users.ToList(),
            Page = page,
            Limit = limit,
            TotalCount = totalCount
        };
    }

    public async Task UpdateUserRoleAsync(int userId, int roleId)
    {
        if (roleId < 1 || roleId > 3)
        {
            throw new ArgumentException("Invalid role ID");
        }

        var affectedRows = await _dbConnection.ExecuteAsync("UPDATE Users SET RoleId = @RoleId WHERE UserId = @UserId", new { RoleId = roleId, UserId = userId });

        if (affectedRows == 0)
        {
            throw new KeyNotFoundException("User not found");
        }
    }

    public async Task DeactivateUserAsync(int userId)
    {
        var affectedRows = await _dbConnection.ExecuteAsync("UPDATE Users SET IsActive = 0 WHERE UserId = @UserId", new { UserId = userId });

        if (affectedRows == 0)
        {
            throw new KeyNotFoundException("User not found");
        }
    }

    public async Task ActivateUserAsync(int userId)
    {
        var affectedRows = await _dbConnection.ExecuteAsync("UPDATE Users SET IsActive = 1 WHERE UserId = @UserId", new { UserId = userId });

        if (affectedRows == 0)
        {
            throw new KeyNotFoundException("User not found");
        }
    }
}