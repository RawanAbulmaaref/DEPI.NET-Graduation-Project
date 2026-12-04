using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using TaskManagementSystem.BLL.Interfaces;

namespace TaskMangementSystem.PL.Authorization
{
    public class PermissionHandler : AuthorizationHandler<PermissionRequirement>
    {
        private readonly IPermissionChecker _checker;
        private readonly ICurrentUserService _currentUser;
        private readonly IHttpContextAccessor _http;

        public PermissionHandler(IPermissionChecker checker,
                                 ICurrentUserService currentUser,
                                 IHttpContextAccessor http)
        {
            _checker = checker;
            _currentUser = currentUser;
            _http = http;
        }

        protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context,
                                                             PermissionRequirement requirement)
        {
            var userId = _currentUser.UserId;
            if (userId == null) return; // not signed in -> requirement fails

            var http = _http.HttpContext;
            var teamId = ReadId(http, "teamId");
            var workspaceId = ReadId(http, "workspaceId");

            if (await _checker.HasPermissionAsync(userId, requirement.Permission, teamId, workspaceId))
                context.Succeed(requirement);
        }

        // looks for the id in the route, then the query string, then the posted form
        private static int? ReadId(HttpContext? http, string key)
        {
            if (http == null) return null;

            var raw = http.GetRouteValue(key)?.ToString()
                      ?? http.Request.Query[key].FirstOrDefault()
                      ?? (http.Request.HasFormContentType ? http.Request.Form[key].FirstOrDefault() : null);

            return int.TryParse(raw, out var id) ? id : null;
        }
    }
}