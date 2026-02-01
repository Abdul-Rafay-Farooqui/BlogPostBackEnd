using BlogAppBackend.Services;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

namespace BlogAppBackend.Middleware;

public class JwtMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IConfiguration _configuration;

    public JwtMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _configuration = configuration;
    }

    public async Task Invoke(HttpContext context, IAuthService authService)
    {
        var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();
        var token = authHeader?.Split(" ").Last()?.Trim(' ', '"');

        if (!string.IsNullOrEmpty(token))
        {
            var segments = token.Split('.').Length;
            Console.WriteLine($"[JwtMiddleware] Token extracted. Length: {token.Length}, Segments: {segments}, StartsWith: {token.Substring(0, Math.Min(token.Length, 10))}...");
            
            if (segments != 3)
            {
                Console.WriteLine($"[JwtMiddleware] WARNING: Token does not have 3 segments. Full Token: {token}");
            }

            await AttachUserToContext(context, authService, token);
        }
        else
        {
            // Only log if it's not a common static file or root request (to avoid noise)
            var path = context.Request.Path.Value;
            if (path != null && (path.Contains("/api/") || path == "/"))
            {
                Console.WriteLine($"[JwtMiddleware] No token found for request to: {path}");
            }
        }

        await _next(context);
    }

    private async Task AttachUserToContext(HttpContext context, IAuthService authService, string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var key = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);
            
            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = jwtSettings["Issuer"],
                ValidateAudience = true,
                ValidAudience = jwtSettings["Audience"],
                ClockSkew = TimeSpan.Zero
            }, out SecurityToken validatedToken);

            var jwtToken = (JwtSecurityToken)validatedToken;
            var userIdClaim = jwtToken.Claims.FirstOrDefault(x => x.Type == "nameid") ?? 
                          jwtToken.Claims.FirstOrDefault(x => x.Type == System.Security.Claims.ClaimTypes.NameIdentifier);

            if (userIdClaim != null)
            {
                var userId = int.Parse(userIdClaim.Value);
                Console.WriteLine($"[JwtMiddleware] Token validated. UserId: {userId}");
                
                var user = await authService.GetUserProfileAsync(userId);
                if (user != null)
                {
                    context.Items["User"] = user;
                    Console.WriteLine($"[JwtMiddleware] User attached to context: {user.Username}");
                }
                else
                {
                    Console.WriteLine($"[JwtMiddleware] User not found in database for Id: {userId}");
                }
            }
            else
            {
                Console.WriteLine("[JwtMiddleware] No nameid or NameIdentifier claim found in token.");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[JwtMiddleware] JWT Validation Error: {ex.Message}");
        }
    }
}
