using System.Security.Claims;
using TaskManagementSystem.BLL.Interfaces;

namespace TaskMangementSystem.PL.Services
{
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _accessor;

        public CurrentUserService(IHttpContextAccessor accessor) => _accessor = accessor;

        private ClaimsPrincipal? User => _accessor.HttpContext?.User;

        public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;
        public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier);
        public string? Email => User?.FindFirstValue(ClaimTypes.Email);
    }
}