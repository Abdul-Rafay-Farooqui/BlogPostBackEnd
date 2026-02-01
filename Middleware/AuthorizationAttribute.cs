using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace BlogAppBackend.Middleware;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AuthorizeAttribute : Attribute, IAuthorizationFilter
{
    private readonly string[] _roles;

    public AuthorizeAttribute(params string[] roles)
    {
        _roles = roles;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.Items["User"];

        if (user == null)
        {
            context.Result = new JsonResult(new { message = "Access token required" })
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };
            return;
        }

        if (_roles.Any() && !_roles.Contains(user.GetType().GetProperty("Role")?.GetValue(user)?.ToString()))
        {
            context.Result = new JsonResult(new { message = $"Access denied. Required role: {string.Join(" or ", _roles)}" })
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }
    }
}