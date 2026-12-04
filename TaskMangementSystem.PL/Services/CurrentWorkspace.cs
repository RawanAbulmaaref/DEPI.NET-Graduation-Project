using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;

namespace TaskMangementSystem.PL.Services
{
    // "Which workspace is the user working in right now?"
    // The choice is kept in a cookie, and re-checked against the database on every request,
    // so a stale or tampered cookie can never open a workspace the user has no access to.
    public interface ICurrentWorkspace
    {
        // Null when nothing is selected (or the selection is no longer valid)
        Task<WorkspaceDetailsDto?> GetAsync();
        void Set(int workspaceId);
        void Clear();
    }

    public class CurrentWorkspace : ICurrentWorkspace
    {
        public const string CookieName = "tf_workspace";

        private readonly IHttpContextAccessor _http;
        private readonly ICurrentUserService _user;
        private readonly IWorkspaceService _workspaces;

        private bool _loaded;
        private WorkspaceDetailsDto? _cached;

        public CurrentWorkspace(IHttpContextAccessor http, ICurrentUserService user, IWorkspaceService workspaces)
        {
            _http = http;
            _user = user;
            _workspaces = workspaces;
        }

        public async Task<WorkspaceDetailsDto?> GetAsync()
        {
            if (_loaded) return _cached;

            if (_user.IsAuthenticated && _user.UserId != null)
            {
                var raw = _http.HttpContext?.Request.Cookies[CookieName];
                if (int.TryParse(raw, out var id))
                    _cached = await _workspaces.GetDetailsAsync(id, _user.UserId);
            }

            _loaded = true;
            return _cached;
        }

        public void Set(int workspaceId)
        {
            var ctx = _http.HttpContext;
            if (ctx == null) return;

            ctx.Response.Cookies.Append(CookieName, workspaceId.ToString(), new CookieOptions
            {
                HttpOnly = true,
                SameSite = SameSiteMode.Lax,
                Secure = ctx.Request.IsHttps,
                Expires = DateTimeOffset.UtcNow.AddDays(30)
            });

            _loaded = false;
            _cached = null;
        }

        public void Clear()
        {
            _http.HttpContext?.Response.Cookies.Delete(CookieName);
            _loaded = true;
            _cached = null;
        }
    }
}
