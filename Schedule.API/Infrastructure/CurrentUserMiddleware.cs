using System.Security.Claims;
using Schedule.BLL.DTO;
using Schedule.BLL.Services.Interfaces;

namespace Schedule.API.Infrastructure;

public class CurrentUserMiddleware
{
    private readonly RequestDelegate _next;

    public CurrentUserMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ICurrentUserContext currentUserContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var idClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var email = context.User.FindFirst(ClaimTypes.Email)?.Value;
            var username = context.User.FindFirst(ClaimTypes.Name)?.Value;
            var role = context.User.FindFirst(ClaimTypes.Role)?.Value;

            if (idClaim != null && int.TryParse(idClaim, out var id))
            {
                currentUserContext.SetUser(new UserDTO
                {
                    Id = id,
                    Email = email ?? string.Empty,
                    Username = username ?? string.Empty,
                    Role = Enum.TryParse<UserRole>(role, out var parsed)
                        ? parsed
                        : UserRole.Student
                });
            }
        }

        await _next(context);
    }
}
