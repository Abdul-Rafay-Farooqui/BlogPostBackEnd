# Blog Application Backend - Complete Documentation

## Table of Contents

1. [Project Overview](#project-overview)
2. [Technology Stack](#technology-stack)
3. [Project Architecture](#project-architecture)
4. [File Structure & Explanations](#file-structure--explanations)
5. [Key Concepts for .NET Beginners](#key-concepts-for-net-beginners)
6. [How Everything Works Together](#how-everything-works-together)

---

## Project Overview

This is a **Blog Application Backend API** built with .NET 10. It provides a REST API that manages:

- **User Authentication** (Registration & Login with JWT tokens)
- **Blog Posts** (Create, Read, Update, Delete)
- **Categories** (Blog post categorization)
- **Comments** (User comments on blog posts)
- **User Management** (Admin can manage users and roles)

The frontend (Angular/React) communicates with this backend via REST API endpoints.

---

## Technology Stack

### Core Framework

- **ASP.NET Core 10** - Modern web framework for building REST APIs
- **C#** - Programming language (similar to Java but more modern)

### Database & Data Access

- **SQL Server** - Relational database
- **Dapper** - Lightweight ORM for data access (simpler than Entity Framework)
- **Dapper** is preferred here because it gives you more control over SQL queries

### Authentication & Security

- **JWT (JSON Web Tokens)** - Token-based authentication
- **BCrypt** - Password hashing for security
- **CORS** - Cross-Origin Resource Sharing for frontend communication

### Additional Libraries

- **Swagger/OpenAPI** - Auto-generated API documentation
- **AspNetCoreRateLimit** - Prevent abuse by limiting requests per IP
- **System.IdentityModel.Tokens.Jwt** - JWT token creation and validation

---

## Project Architecture

This project follows **Layered Architecture Pattern**:

```
┌─────────────────────────────────────┐
│   Controllers (HTTP Endpoints)       │  ← Receives API requests
├─────────────────────────────────────┤
│   Services (Business Logic)          │  ← Contains all app logic
├─────────────────────────────────────┤
│   Data Access (Database Queries)     │  ← Communicates with database
├─────────────────────────────────────┤
│   Database (SQL Server)              │  ← Stores data
└─────────────────────────────────────┘
```

- **Controllers**: Handle HTTP requests and responses
- **Services**: Contain business logic (validation, calculations, etc.)
- **Data Access**: Execute queries to the database
- **Middleware**: Process requests before they reach controllers
- **DTOs**: Convert data between API and services
- **Models**: Represent database entities

---

## File Structure & Explanations

### 1. **Program.cs** (The Application Entry Point)

**What it does:** This is where your entire application is configured and started. Think of it as the "main" method that sets up everything.

**Key responsibilities:**

- **Creates the WebApplication builder** - Sets up the ASP.NET Core application
- **Registers services** - Tells the app what classes to use for dependency injection
- **Configures authentication** - Sets up JWT token validation
- **Configures CORS** - Allows frontend to communicate with backend
- **Sets up Rate Limiting** - Prevents users from making too many requests
- **Configures Swagger** - Auto-generates API documentation

**Example configurations:**

```csharp
// Registers AuthService when IAuthService is requested
builder.Services.AddScoped<IAuthService, AuthService>();

// Configures JWT validation
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options => { ... });
```

**Key concept: Dependency Injection**
Instead of creating objects manually, ASP.NET Core creates them for you and "injects" them into classes that need them.

---

### 2. **appsettings.json** (Configuration File)

**What it does:** Stores application settings like database connection strings, JWT secret keys, and allowed origins.

**Important settings explained:**

```json
{
  "ConnectionStrings": {
    // How to connect to your SQL Server database
    "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=BlogAppDB;..."
  },

  "JwtSettings": {
    "SecretKey": "your-secret-key", // Used to sign JWT tokens
    "Issuer": "BlogAppBackend", // Who issued the token
    "Audience": "BlogAppFrontend", // Who can use the token
    "ExpirationInHours": 24 // Token expires after 24 hours
  },

  "Cors": {
    "AllowedOrigins": ["http://localhost:4200"] // Frontend URL allowed
  },

  "RateLimiting": {
    "GeneralRules": [
      {
        "Endpoint": "*", // All endpoints
        "Period": "15m", // Time period
        "Limit": 100 // Max 100 requests per 15 minutes
      }
    ]
  }
}
```

---

### 3. **Models/** (Database Table Representations)

Models represent the structure of data in your database. Each property becomes a column in the database table.

#### **Models/User.cs**

```csharp
public class User
{
    public int UserId { get; set; }           // Primary key (unique identifier)
    public string Username { get; set; }      // User's login name
    public string Email { get; set; }         // User's email
    public string PasswordHash { get; set; }  // Encrypted password (NEVER store plain passwords!)
    public int RoleId { get; set; }           // Foreign key to Roles table
    public bool IsActive { get; set; }        // Is user active (not deactivated)
    public DateTime CreatedAt { get; set; }   // When user registered

    // Navigation properties (relationships)
    public Role Role { get; set; }                    // User's role (Admin, Author, Reader)
    public ICollection<BlogPost> BlogPosts { get; set; }  // User's blog posts
}
```

**Key concepts:**

- `{ get; set; }` - Property that can be read and written
- Navigation properties establish relationships between tables
- `ICollection<>` means a collection (list) of related items

#### **Models/BlogPost.cs**

```csharp
public class BlogPost
{
    public int BlogPostId { get; set; }      // Unique identifier
    public string Title { get; set; }        // Blog title
    public string Content { get; set; }      // Blog content/body
    public int AuthorId { get; set; }        // Who wrote it (FK to Users)
    public int CategoryId { get; set; }      // Category (FK to Categories)
    public string Status { get; set; }       // "Draft" or "Published"
    public DateTime CreatedAt { get; set; }  // Creation date
    public DateTime UpdatedAt { get; set; }  // Last update date

    // Relationships
    public User Author { get; set; }              // The author of this post
    public Category Category { get; set; }        // The category
    public ICollection<Comment> Comments { get; set; }  // Comments on this post
}
```

#### **Models/Category.cs & Models/Role.cs**

Similar to above - they represent Categories and User Roles (Admin, Author, Reader).

---

### 4. **DTOs/** (Data Transfer Objects)

DTOs are classes used to transfer data between the API and the frontend. They're different from Models because:

- DTOs don't include sensitive data
- DTOs have only the data the frontend needs
- Models map to database tables exactly, DTOs map to API contracts

#### **DTOs/UserDto.cs**

```csharp
public class UserDto
{
    public int Id { get; set; }
    public string Username { get; set; }
    public string Email { get; set; }
    public string Role { get; set; }
    public DateTime CreatedAt { get; set; }
    // Notice: NO PasswordHash! Never send passwords to frontend
}

public class CreateUserDto
{
    public string Username { get; set; }
    public string Email { get; set; }
    public string Password { get; set; }    // Raw password (will be hashed)
    public string? Role { get; set; }       // Optional role
}

public class LoginDto
{
    public string Email { get; set; }
    public string Password { get; set; }
}

public class AuthResponseDto  // What API returns after login
{
    public string Token { get; set; }       // JWT token
    public UserDto User { get; set; }       // User information
}
```

#### **DTOs/BlogPostDto.cs**

```csharp
public class BlogPostDto
{
    public int BlogPostId { get; set; }
    public string Title { get; set; }
    public string Content { get; set; }
    public int AuthorId { get; set; }
    public string AuthorName { get; set; }   // Already converted to name
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } // Already converted to name
    public string Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public int CommentCount { get; set; }
}
```

**Why DTOs?** API contracts are explicit and separate from database schema. You can change the database without changing the API.

---

### 5. **Controllers/** (HTTP Endpoints)

Controllers handle incoming HTTP requests and return responses. Each controller handles one resource type.

#### **Controllers/AuthController.cs** (Authentication)

```csharp
[ApiController]
[Route("api/[controller]")]  // URL: /api/auth
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;  // Injected dependency

    // Constructor (dependency injection happens here)
    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]  // POST /api/auth/register
    public async Task<ActionResult<AuthResponseDto>> Register(CreateUserDto userDto)
    {
        // Validation
        if (userDto.Username.Length < 3)
            return BadRequest(new { message = "Username must be at least 3 characters" });

        // Business logic is in the service
        var result = await _authService.RegisterAsync(userDto);

        // Return response
        return CreatedAtAction(nameof(Register), result);
    }

    [HttpPost("login")]  // POST /api/auth/login
    public async Task<ActionResult<AuthResponseDto>> Login(LoginDto loginDto)
    {
        try
        {
            var result = await _authService.LoginAsync(loginDto);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpGet("profile")]  // GET /api/auth/profile
    [Authorize]  // This endpoint requires authentication
    public async Task<ActionResult<UserDto>> GetProfile()
    {
        var user = (dynamic)HttpContext.Items["User"]!;  // Get user from context
        var result = await _authService.GetUserProfileAsync(user.Id);
        return Ok(result);
    }
}
```

**HTTP Method Mapping:**

- `[HttpGet]` - Retrieve data (no body)
- `[HttpPost]` - Create data (with body)
- `[HttpPut]` - Update data (with body)
- `[HttpDelete]` - Delete data

**Status Codes Returned:**

- `200 OK` - Success
- `201 Created` - Resource created
- `400 Bad Request` - Invalid input
- `401 Unauthorized` - Missing token or invalid
- `403 Forbidden` - Authenticated but not allowed
- `404 Not Found` - Resource doesn't exist
- `500 Internal Server Error` - Server error

#### **Controllers/BlogController.cs** (Blog Posts)

```csharp
[ApiController]
[Route("api/[controller]")]
public class BlogController : ControllerBase
{
    private readonly IBlogPostService _blogPostService;

    [HttpGet]  // GET /api/blog
    public async Task<ActionResult<PaginatedResponseDto<BlogPostDto>>> GetAllBlogs(
        [FromQuery] int page = 1,      // Query parameter: ?page=1
        [FromQuery] int limit = 10,    // Query parameter: ?limit=10
        [FromQuery] int? category = null,
        [FromQuery] int? author = null,
        [FromQuery] string status = "Published")
    {
        var result = await _blogPostService.GetAllBlogsAsync(page, limit, category, author, status);
        return Ok(result);
    }

    [HttpGet("{id}")]  // GET /api/blog/5
    [Authorize]
    public async Task<ActionResult<BlogPostDto>> GetBlogById(int id)
    {
        var user = (dynamic)HttpContext.Items["User"]!;
        var result = await _blogPostService.GetBlogByIdAsync(id, user.Role, user.Id);

        if (result == null)
            return NotFound(new { message = "Blog post not found" });

        return Ok(result);
    }

    [HttpPost]  // POST /api/blog
    [Authorize]
    public async Task<ActionResult<BlogPostDto>> CreateBlog([FromBody] CreateBlogPostDto blogDto)
    {
        var user = (dynamic)HttpContext.Items["User"]!;
        var result = await _blogPostService.CreateBlogPostAsync(blogDto, user.Id);
        return CreatedAtAction(nameof(GetBlogById), new { id = result.BlogPostId }, result);
    }

    [HttpPut("{id}")]  // PUT /api/blog/5
    [Authorize]
    public async Task<IActionResult> UpdateBlog(int id, [FromBody] UpdateBlogPostDto blogDto)
    {
        var user = (dynamic)HttpContext.Items["User"]!;
        var result = await _blogPostService.UpdateBlogPostAsync(id, blogDto, user.Role, user.Id);
        return Ok(result);
    }

    [HttpDelete("{id}")]  // DELETE /api/blog/5
    [Authorize]
    public async Task<IActionResult> DeleteBlog(int id)
    {
        var user = (dynamic)HttpContext.Items["User"]!;
        await _blogPostService.DeleteBlogPostAsync(id, user.Role, user.Id);
        return NoContent();  // 204 No Content
    }
}
```

#### **Controllers/UserController.cs** (User Management)

```csharp
[ApiController]
[Route("api/[controller]")]
public class UserController : ControllerBase
{
    [HttpGet]  // GET /api/user
    [Authorize("Admin")]  // Only Admin can access
    public async Task<ActionResult<PaginatedResponseDto<UserDto>>> GetAllUsers(...)
    {
        // Only Admin role can call this
    }

    [HttpPut("{id}/role")]  // PUT /api/user/5/role
    [Authorize("Admin")]
    public async Task<IActionResult> UpdateUserRole(int id, UpdateUserRoleDto dto)
    {
        // Change a user's role
    }

    [HttpPut("{id}/deactivate")]  // PUT /api/user/5/deactivate
    [Authorize("Admin")]
    public async Task<IActionResult> DeactivateUser(int id)
    {
        // Disable a user account
    }
}
```

#### **Controllers/CategoryController.cs** (Categories)

Similar to other controllers but handles category management.

---

### 6. **Services/** (Business Logic)

Services contain all the business logic. Controllers call services, services access the database.

#### **Services/IAuthService.cs** (Interface)

```csharp
public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(CreateUserDto userDto);
    Task<AuthResponseDto> LoginAsync(LoginDto loginDto);
    Task<UserDto?> GetUserProfileAsync(int userId);
    string GenerateJwtToken(int userId, string email, string role);
}
```

**What is an Interface?** A contract that says "any class implementing this must have these methods." It allows you to swap implementations without changing code that uses them.

#### **Services/AuthService.cs** (Implementation)

```csharp
public class AuthService : IAuthService  // Implements the interface
{
    private readonly IDbConnection _dbConnection;  // Database connection
    private readonly IConfiguration _configuration;  // App settings

    // Constructor receives dependencies
    public AuthService(IDbConnection dbConnection, IConfiguration configuration)
    {
        _dbConnection = dbConnection;
        _configuration = configuration;
    }

    public async Task<AuthResponseDto> RegisterAsync(CreateUserDto userDto)
    {
        // 1. Check if user already exists
        var existingUser = await _dbConnection.QueryFirstOrDefaultAsync<User>(
            "SELECT * FROM Users WHERE Email = @Email",
            new { Email = userDto.Email });

        if (existingUser != null)
            throw new InvalidOperationException("User already exists");

        // 2. Hash password using BCrypt
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(userDto.Password);
        // BCrypt: password123 → $2a$11$xxxxxxxxxxxxxxxxxxxx... (hashed)

        // 3. Insert user into database
        var insertSql = @"
            INSERT INTO Users (Username, Email, PasswordHash, RoleId, IsActive, CreatedAt)
            VALUES (@Username, @Email, @PasswordHash, @RoleId, @IsActive, @CreatedAt);
            SELECT CAST(SCOPE_IDENTITY() as int);";  // Returns the new user's ID

        var userId = await _dbConnection.ExecuteScalarAsync<int>(insertSql, userParams);

        // 4. Get the created user
        var user = await GetUserWithRoleByIdAsync(userId);

        // 5. Generate JWT token
        var token = GenerateJwtToken(user!.UserId, user.Email, user.Role.RoleName);

        // 6. Return response
        return new AuthResponseDto
        {
            Token = token,
            User = new UserDto { ... }
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto loginDto)
    {
        // 1. Find user by email
        var user = await _dbConnection.QueryAsync<User, Role, User>(
            @"SELECT u.*, r.* FROM Users u
              INNER JOIN Roles r ON u.RoleId = r.RoleId
              WHERE u.Email = @Email",
            (user, role) => { user.Role = role; return user; },
            new { Email = loginDto.Email }
        );

        // 2. Check user exists and is active
        if (user == null || !user.IsActive)
            throw new UnauthorizedAccessException("Invalid credentials");

        // 3. Verify password using BCrypt
        if (!BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Invalid credentials");

        // 4. Generate JWT token
        var token = GenerateJwtToken(user.UserId, user.Email, user.Role.RoleName);

        // 5. Return response
        return new AuthResponseDto { Token = token, User = ... };
    }

    public string GenerateJwtToken(int userId, string email, string role)
    {
        var jwtSettings = _configuration.GetSection("JwtSettings");
        var secretKey = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);

        var claims = new[]
        {
            new Claim("UserId", userId.ToString()),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, role)
        };

        var key = new SymmetricSecurityKey(secretKey);
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: jwtSettings["Issuer"],
            audience: jwtSettings["Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(24),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
```

**Key concepts:**

- `async/await` - For operations that take time (database, APIs)
- `Task<T>` - Represents async work that returns type T
- Dapper queries execute SQL and map results to objects

#### **Services/IBlogPostService.cs & BlogPostService.cs**

```csharp
public interface IBlogPostService
{
    Task<PaginatedResponseDto<BlogPostDto>> GetAllBlogsAsync(int page, int limit, int? categoryFilter, int? authorFilter, string statusFilter);
    Task<BlogPostDto?> GetBlogByIdAsync(int blogPostId, string? userRole, int? userId);
    Task<BlogPostDto> CreateBlogPostAsync(CreateBlogPostDto blogDto, int authorId);
    Task<BlogPostDto> UpdateBlogPostAsync(int blogPostId, UpdateBlogPostDto blogDto, string userRole, int userId);
    Task DeleteBlogPostAsync(int blogPostId, string userRole, int userId);
    Task<PaginatedResponseDto<BlogPostDto>> GetUserBlogsAsync(int userId, int page, int limit);
    Task<PaginatedResponseDto<BlogPostDto>> SearchBlogsAsync(string searchTerm, int page, int limit);
}

public class BlogPostService : IBlogPostService
{
    private readonly IDbConnection _dbConnection;

    public async Task<PaginatedResponseDto<BlogPostDto>> GetAllBlogsAsync(int page, int limit, int? categoryFilter, int? authorFilter, string statusFilter)
    {
        // Build dynamic SQL query
        var sql = @"
            SELECT bp.*, u.Username AS AuthorName, c.CategoryName,
                   (SELECT COUNT(*) FROM Comments WHERE BlogPostId = bp.BlogPostId) AS CommentCount
            FROM BlogPosts bp
            INNER JOIN Users u ON bp.AuthorId = u.UserId
            INNER JOIN Categories c ON bp.CategoryId = c.CategoryId
            WHERE bp.Status = @StatusFilter";

        var parameters = new DynamicParameters();
        parameters.Add("StatusFilter", statusFilter);

        // Add optional filters
        if (categoryFilter.HasValue)
        {
            sql += " AND bp.CategoryId = @CategoryFilter";
            parameters.Add("CategoryFilter", categoryFilter.Value);
        }

        // Count total records
        var countSql = $"SELECT COUNT(*) FROM ({sql}) AS t";
        var totalCount = await _dbConnection.ExecuteScalarAsync<int>(countSql, parameters);

        // Get paginated data
        sql += " ORDER BY bp.CreatedAt DESC OFFSET @Offset ROWS FETCH NEXT @Limit ROWS ONLY";
        parameters.Add("Offset", (page - 1) * limit);
        parameters.Add("Limit", limit);

        var blogs = await _dbConnection.QueryAsync<BlogPostDto>(sql, parameters);

        // Return with pagination info
        return new PaginatedResponseDto<BlogPostDto>
        {
            Data = blogs.ToList(),
            Page = page,
            Limit = limit,
            TotalCount = totalCount
        };
    }

    public async Task<BlogPostDto> CreateBlogPostAsync(CreateBlogPostDto blogDto, int authorId)
    {
        // Validate category exists
        var categoryExists = await _dbConnection.ExecuteScalarAsync<bool>(
            "SELECT COUNT(1) FROM Categories WHERE CategoryId = @CategoryId",
            new { blogDto.CategoryId });

        if (!categoryExists)
            throw new ArgumentException($"Category with ID {blogDto.CategoryId} does not exist.");

        // Insert blog post
        var insertSql = @"
            INSERT INTO BlogPosts (Title, Content, AuthorId, CategoryId, Status, CreatedAt, UpdatedAt)
            VALUES (@Title, @Content, @AuthorId, @CategoryId, @Status, @CreatedAt, @UpdatedAt);
            SELECT CAST(SCOPE_IDENTITY() as int);";

        var newBlogId = await _dbConnection.ExecuteScalarAsync<int>(insertSql, new
        {
            Title = blogDto.Title,
            Content = blogDto.Content,
            AuthorId = authorId,
            CategoryId = blogDto.CategoryId,
            Status = blogDto.Status ?? "Draft",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        // Return the created blog
        return await GetBlogByIdAsync(newBlogId, "Admin", authorId);
    }
}
```

#### **Services/ICategoryService.cs & CategoryService.cs**

Similar pattern - interface defines what methods exist, implementation does the work.

#### **Services/IUserService.cs & UserService.cs**

Handles user management operations like updating roles, deactivating/activating users.

---

### 7. **Middleware/** (Request Processing)

Middleware processes requests as they come in, before they reach controllers.

#### **Middleware/JwtMiddleware.cs** (Token Validation)

```csharp
public class JwtMiddleware
{
    private readonly RequestDelegate _next;  // Next middleware in pipeline
    private readonly IConfiguration _configuration;

    public JwtMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _configuration = configuration;
    }

    public async Task Invoke(HttpContext context, IAuthService authService)
    {
        // 1. Extract token from "Authorization: Bearer <token>" header
        var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
        var token = authHeader?.Split(" ").Last()?.Trim(' ', '"');

        // 2. If token exists, validate it and attach user to context
        if (!string.IsNullOrEmpty(token))
        {
            await AttachUserToContext(context, authService, token);
        }

        // 3. Pass to next middleware
        await _next(context);
    }

    private async Task AttachUserToContext(HttpContext context, IAuthService authService, string token)
    {
        try
        {
            // Validate JWT token using secret key
            var tokenHandler = new JwtSecurityTokenHandler();
            var secretKey = Encoding.UTF8.GetBytes(_configuration["JwtSettings:SecretKey"]!);

            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(secretKey),
                ValidateIssuer = true,
                ValidIssuer = _configuration["JwtSettings:Issuer"],
                ValidateAudience = true,
                ValidAudience = _configuration["JwtSettings:Audience"],
                ClockSkew = TimeSpan.Zero
            }, out SecurityToken validatedToken);

            // Extract claims from token
            var jwtToken = (JwtSecurityToken)validatedToken;
            var userId = int.Parse(jwtToken.Claims.First(x => x.Type == "UserId").Value);

            // Attach user object to context so controllers can access it
            context.Items["User"] = new { Id = userId, /* other claims */ };
        }
        catch (Exception ex)
        {
            // Token is invalid - don't attach user (will fail authorization if [Authorize] is used)
            Console.WriteLine($"Token validation failed: {ex.Message}");
        }
    }
}
```

**How it works:**

1. Request comes in → JwtMiddleware extracts and validates token
2. If valid, user info is attached to `HttpContext.Items["User"]`
3. Request continues to controllers, which can access the user via `HttpContext.Items["User"]`
4. Response sent back

#### **Middleware/AuthorizationAttribute.cs** (Role-Based Access Control)

```csharp
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AuthorizeAttribute : Attribute, IAuthorizationFilter
{
    private readonly string[] _roles;  // Required roles

    public AuthorizeAttribute(params string[] roles)
    {
        _roles = roles;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        // Get user from context (attached by JwtMiddleware)
        var user = context.HttpContext.Items["User"];

        // No user = not authenticated
        if (user == null)
        {
            context.Result = new JsonResult(new { message = "Access token required" })
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };
            return;
        }

        // If specific roles are required, check them
        if (_roles.Any())
        {
            var userRole = user.GetType().GetProperty("Role")?.GetValue(user)?.ToString();
            if (!_roles.Contains(userRole))
            {
                context.Result = new JsonResult(new { message = $"Access denied. Required role: {string.Join(" or ", _roles)}" })
                {
                    StatusCode = StatusCodes.Status403Forbidden
                };
            }
        }
    }
}

// Usage in controllers:
[Authorize]  // Any authenticated user
[Authorize("Admin")]  // Only Admin role
[Authorize("Admin", "Author")]  // Admin or Author role
```

---

### 8. **Data/** (Database Connection)

#### **Data/DbConnectionFactory.cs**

```csharp
public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}

public class DbConnectionFactory : IDbConnectionFactory
{
    private readonly IConfiguration _configuration;

    public DbConnectionFactory(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public IDbConnection CreateConnection()
    {
        // Creates a new SQL Server connection using connection string from appsettings.json
        return new SqlConnection(
            _configuration.GetConnectionString("DefaultConnection")
        );
    }
}
```

**Why a factory?** It centralizes connection creation. If you need to change the database later, you only change this one class.

---

### 9. **Backend.csproj** (Project Configuration)

This XML file defines:

- **Target Framework**: `net10.0` (what version of .NET)
- **NuGet Packages**: External libraries used

```xml
<ItemGroup>
    <PackageReference Include="BCrypt.Net-Next" Version="4.0.3" />
    <!-- Password hashing library -->

    <PackageReference Include="Dapper" Version="2.1.66" />
    <!-- Lightweight ORM for database access -->

    <PackageReference Include="AspNetCoreRateLimit" Version="5.0.0" />
    <!-- Rate limiting to prevent abuse -->

    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.2" />
    <!-- JWT authentication -->
</ItemGroup>
```

---

## Key Concepts for .NET Beginners

### 1. **Async/Await Pattern**

```csharp
// Async methods take time (database, network calls)
public async Task<User> GetUserAsync(int id)
{
    // 'await' waits for the operation without blocking
    var user = await _dbConnection.QueryFirstOrDefaultAsync<User>(...);
    return user;
}

// Calling async method
var user = await authService.GetUserProfileAsync(userId);
```

**Why?** Allows the application to handle many requests efficiently without waiting for each one to complete.

### 2. **Dependency Injection**

```csharp
// Instead of creating objects inside the class:
public class BadExample
{
    private readonly AuthService _authService = new AuthService(); // ❌ Tightly coupled
}

// ASP.NET creates and provides them:
public class GoodExample
{
    private readonly IAuthService _authService;  // ✅ Loosely coupled

    public GoodExample(IAuthService authService)  // Injected here
    {
        _authService = authService;
    }
}
```

### 3. **DTOs vs Models**

```csharp
// Model - directly maps to database
public class User  // Database table
{
    public int UserId { get; set; }
    public string PasswordHash { get; set; }  // Secret - never expose
}

// DTO - what API returns to frontend
public class UserDto  // API response
{
    public int Id { get; set; }
    // No PasswordHash!
}
```

### 4. **Attributes**

```csharp
[HttpGet]  // Attribute says this method handles GET requests
[Authorize]  // Attribute says this requires authentication
[Route("api/user")]  // Attribute defines the URL

public class AuthController : ControllerBase
{
    public async Task<ActionResult<UserDto>> GetProfile() { }
}
```

### 5. **JWT Tokens**

A JWT token is a signed JSON object that contains user information:

```
Header.Payload.Signature

eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.
eyJVc2VySWQiOiI1IiwiRW1haWwiOiJ1c2VyQGV4YW1wbGUuY29tIiwicm9sZSI6IkFkbWluIn0.
TJVA95OrM7E2cBab30RMHrHDcEfxjoYZgeFONFh7HgQ
```

- **Header**: Token type (JWT) and algorithm (HS256)
- **Payload**: User data (claims) - **NOT encrypted, just encoded**
- **Signature**: Proves the token wasn't tampered with

**Flow:**

1. User logs in → Server creates JWT token with user info → Sends to frontend
2. Frontend stores token
3. Frontend sends token in `Authorization: Bearer <token>` header with each request
4. Server validates token signature (proves it came from this server)
5. Server extracts user info from token

### 6. **BCrypt Password Hashing**

```csharp
// Registration
var plainPassword = "password123";
var hashed = BCrypt.Net.BCrypt.HashPassword(plainPassword);
// Result: $2a$11$xxxxxxxxxxxxxxxxxxxx... (one-way encryption)

// Login
var plainPassword = "password123";
var hashed = "$2a$11$xxxxxxxxxxxxxxxxxxxx...";
if (BCrypt.Net.BCrypt.Verify(plainPassword, hashed))
    // Password is correct!
```

**Why BCrypt?**

- One-way encryption (can't decrypt)
- Slow (prevents brute force attacks)
- Includes salt (prevents rainbow table attacks)

### 7. **REST API Status Codes**

```
200 OK - Request succeeded
201 Created - Resource created successfully
400 Bad Request - Invalid input
401 Unauthorized - Need to login
403 Forbidden - Authenticated but not allowed
404 Not Found - Resource doesn't exist
500 Internal Server Error - Server bug
```

### 8. **Nullable Types**

```csharp
string? name = null;           // Can be null (nullable)
string name2 = "John";         // Cannot be null
int? age = null;               // Nullable int
int age2 = 25;                 // Non-nullable int

// Check before using
if (name != null)
{
    Console.WriteLine(name.Length);
}
```

---

## How Everything Works Together

### **User Registration Flow**

```
1. Frontend sends POST /api/auth/register with username, email, password
   ↓
2. AuthController.Register() receives the request
   ↓
3. Validates input (username length, email format, password strength)
   ↓
4. Calls _authService.RegisterAsync(userDto)
   ↓
5. AuthService:
   - Checks if user already exists in database
   - Hashes password using BCrypt
   - Inserts new user into Users table
   - Generates JWT token with user's ID, email, role
   ↓
6. Returns JWT token + user info to frontend
   ↓
7. Frontend stores token in localStorage/sessionStorage
```

### **Getting Blogs Flow**

```
1. Frontend sends GET /api/blog?page=1&limit=10&status=Published
   ↓
2. JwtMiddleware intercepts request
   - Extracts token from Authorization header
   - Validates token signature
   - Attaches user info to HttpContext.Items["User"]
   ↓
3. BlogController.GetAllBlogs() receives request
   ↓
4. Calls _blogPostService.GetAllBlogsAsync(page, limit, ...)
   ↓
5. BlogPostService:
   - Builds SQL query with filters
   - Executes COUNT query to get total records
   - Executes SELECT query with pagination (OFFSET/FETCH)
   - Maps results to BlogPostDto objects
   ↓
6. Returns PaginatedResponse with:
   - Data: List of blog posts
   - Page, Limit, TotalCount for pagination
   ↓
7. Frontend receives response and displays blogs
```

### **Creating a Blog Post Flow (Authenticated)**

```
1. Frontend sends POST /api/blog with title, content, categoryId
   Headers: Authorization: Bearer <jwt_token>
   ↓
2. JwtMiddleware:
   - Validates JWT token
   - Extracts user ID from token
   - Attaches user to context
   ↓
3. BlogController.CreateBlog()
   - [Authorize] attribute checks if user is attached to context
   - Gets user info from HttpContext.Items["User"]
   ↓
4. Calls _blogPostService.CreateBlogPostAsync(blogDto, userId)
   ↓
5. BlogPostService:
   - Validates category exists
   - Inserts blog post into database
   - Returns created blog with all details
   ↓
6. Controller returns 201 Created with blog details
   ↓
7. Frontend shows success message
```

### **Updating Blog (Authorization Check)**

```
1. User sends PUT /api/blog/5 with updates
   ↓
2. BlogController.UpdateBlog():
   - Gets user from context (user ID, role)
   ↓
3. BlogPostService.UpdateBlogPostAsync():
   - Gets current blog from database
   - Checks: Is user the author OR is user admin?
   - If no: throw UnauthorizedAccessException
   - If yes: Update the blog
   ↓
4. Return updated blog or 403 Forbidden
```

---

## Database Tables

While not shown in the code files, the database has these tables:

```sql
Users
├── UserId (PK)
├── Username
├── Email
├── PasswordHash
├── RoleId (FK to Roles)
├── IsActive
└── CreatedAt

BlogPosts
├── BlogPostId (PK)
├── Title
├── Content
├── AuthorId (FK to Users)
├── CategoryId (FK to Categories)
├── Status (Draft/Published)
├── CreatedAt
└── UpdatedAt

Categories
├── CategoryId (PK)
├── CategoryName
├── Description
└── CreatedAt

Comments
├── CommentId (PK)
├── BlogPostId (FK to BlogPosts)
├── AuthorId (FK to Users)
├── Content
└── CreatedAt

Roles
├── RoleId (PK)
└── RoleName (Admin, Author, Reader)
```

---

## Quick Reference: API Endpoints

### Authentication

- `POST /api/auth/register` - Register new user
- `POST /api/auth/login` - Login and get JWT token
- `GET /api/auth/profile` - Get current user profile [Authorize]

### Blog Posts

- `GET /api/blog` - Get all published blogs (paginated)
- `GET /api/blog?category=1` - Filter by category
- `GET /api/blog/search?q=keyword` - Search blogs
- `GET /api/blog/{id}` - Get single blog [Authorize]
- `POST /api/blog` - Create new blog [Authorize]
- `PUT /api/blog/{id}` - Update blog [Authorize]
- `DELETE /api/blog/{id}` - Delete blog [Authorize]
- `GET /api/blog/user/my-blogs` - Get user's own blogs [Authorize]

### Categories

- `GET /api/category` - Get all categories
- `GET /api/category/{id}` - Get single category
- `POST /api/category` - Create category [Authorize: Admin]
- `PUT /api/category/{id}` - Update category [Authorize: Admin]
- `DELETE /api/category/{id}` - Delete category [Authorize: Admin]

### Users (Admin Only)

- `GET /api/user` - Get all users [Authorize: Admin]
- `PUT /api/user/{id}/role` - Update user role [Authorize: Admin]
- `PUT /api/user/{id}/deactivate` - Deactivate user [Authorize: Admin]
- `PUT /api/user/{id}/activate` - Activate user [Authorize: Admin]

---

## Summary

This Blog Backend Application demonstrates:

✅ **Clean Architecture** - Separation of concerns (Controllers, Services, Data)
✅ **Security** - JWT authentication, password hashing, CORS
✅ **Scalability** - Dependency injection, interfaces, async operations
✅ **Best Practices** - DTOs, error handling, input validation
✅ **API Design** - RESTful endpoints, proper HTTP methods and status codes

The application follows the **Dependency Injection** pattern where each layer depends on abstractions (interfaces) rather than concrete implementations, making it flexible and testable.

---

**Last Updated:** January 31, 2026
**Created for:** .NET Beginners Learning Backend Development
