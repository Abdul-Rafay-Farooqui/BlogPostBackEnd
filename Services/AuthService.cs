using BlogAppBackend.DTOs;
using BlogAppBackend.Models;
using Dapper;
using System.Data;
using System.Security.Claims;
using System.Text;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;

namespace BlogAppBackend.Services;

public class AuthService : IAuthService
{
    private readonly IDbConnection _dbConnection;
    private readonly IConfiguration _configuration;

    public AuthService(IDbConnection dbConnection, IConfiguration configuration)
    {
        _dbConnection = dbConnection;
        _configuration = configuration;
    }

    public async Task<AuthResponseDto> RegisterAsync(CreateUserDto userDto)
    {
        // Check if user already exists
        var existingUserParams = new { Email = userDto.Email, Username = userDto.Username };
        var existingUser = await _dbConnection.QueryFirstOrDefaultAsync<User>(
            "SELECT * FROM Users WHERE Email = @Email OR Username = @Username", existingUserParams);
        
        if (existingUser != null)
        {
            if (existingUser.Email == userDto.Email)
                throw new InvalidOperationException("User with this email already exists");
            else
                throw new InvalidOperationException("Username already taken");
        }

        // Hash password
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(userDto.Password);

        // Determine role ID
        int roleId = 2; // Default to Reader
        if (userDto.Role == "Admin") roleId = 1;
        else if (userDto.Role == "Reader") roleId = 3;

        // Create user
        var insertSql = @"
            INSERT INTO Users (Username, Email, PasswordHash, RoleId, IsActive, CreatedAt) 
            VALUES (@Username, @Email, @PasswordHash, @RoleId, @IsActive, @CreatedAt);
            SELECT CAST(SCOPE_IDENTITY() as int);";

        var userParams = new
        {
            Username = userDto.Username,
            Email = userDto.Email,
            PasswordHash = passwordHash,
            RoleId = roleId,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var userId = await _dbConnection.ExecuteScalarAsync<int>(insertSql, userParams);

        // Get user with role
        var createdUser = await GetUserWithRoleByIdAsync(userId);

        var token = GenerateJwtToken(createdUser!.UserId, createdUser.Email, createdUser.Role.RoleName);

        return new AuthResponseDto
        {
            Token = token,
            User = new UserDto
            {
                Id = createdUser.UserId,
                Username = createdUser.Username,
                Email = createdUser.Email,
                Role = createdUser.Role.RoleName,
                CreatedAt = createdUser.CreatedAt
            }
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto loginDto)
    {
        var sql = @"
            SELECT u.*, r.RoleId, r.RoleName 
            FROM Users u 
            INNER JOIN Roles r ON u.RoleId = r.RoleId 
            WHERE u.Email = @Email";

        var users = await _dbConnection.QueryAsync<User, Role, User>(sql, (user, role) =>
        {
            user.Role = role;
            return user;
        }, new { Email = loginDto.Email }, splitOn: "RoleId");

        var user = users.FirstOrDefault();

        if (user == null || !user.IsActive)
        {
            throw new UnauthorizedAccessException("Invalid credentials");
        }

        if (!BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Invalid credentials");
        }

        var token = GenerateJwtToken(user.UserId, user.Email, user.Role.RoleName);

        return new AuthResponseDto
        {
            Token = token,
            User = new UserDto
            {
                Id = user.UserId,
                Username = user.Username,
                Email = user.Email,
                Role = user.Role.RoleName,
                CreatedAt = user.CreatedAt
            }
        };
    }

    public async Task<UserDto?> GetUserProfileAsync(int userId)
    {
        var user = await GetUserWithRoleByIdAsync(userId);

        if (user == null || !user.IsActive) return null;

        return new UserDto
        {
            Id = user.UserId,
            Username = user.Username,
            Email = user.Email,
            Role = user.Role.RoleName,
            CreatedAt = user.CreatedAt
        };
    }

    private async Task<User?> GetUserWithRoleByIdAsync(int userId)
    {
        var sql = @"
            SELECT u.*, r.RoleId, r.RoleName 
            FROM Users u 
            INNER JOIN Roles r ON u.RoleId = r.RoleId 
            WHERE u.UserId = @UserId";

        var users = await _dbConnection.QueryAsync<User, Role, User>(sql, (user, role) =>
        {
            user.Role = role;
            return user;
        }, new { UserId = userId }, splitOn: "RoleId");

        return users.FirstOrDefault();
    }

    public string GenerateJwtToken(int userId, string email, string role)
    {
        var jwtSettings = _configuration.GetSection("JwtSettings");
        var secretKey = jwtSettings["SecretKey"];
        var issuer = jwtSettings["Issuer"];
        var audience = jwtSettings["Audience"];
        var expirationInHours = int.Parse(jwtSettings["ExpirationInHours"] ?? "24");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, role)
        };

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddHours(expirationInHours),
            Issuer = issuer,
            Audience = audience,
            SigningCredentials = credentials
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }
}