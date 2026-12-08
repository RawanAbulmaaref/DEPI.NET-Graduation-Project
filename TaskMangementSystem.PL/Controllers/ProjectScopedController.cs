using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskMangementSystem.PL.Services;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Controllers
{
    // Base for the screens that work on one project of the current workspace.
    // It reads the workspace cookie, lists the projects the user may use, and picks one.
    [Authorize]
    public abstract class ProjectScopedController : Controller
    {
        private readonly IProjectPickerService _picker;
        private readonly IPermissionChecker _permissions;
        private readonly ICurrentWorkspace _current;
        private readonly ICurrentUserService _currentUser;

        protected ProjectScopedController(IProjectPickerService picker,
                                          IPermissionChecker permissions,
                                          ICurrentWorkspace current,
                                          ICurrentUserService currentUser)
        {
            _picker = picker;
            _permissions = permissions;
            _current = current;
            _currentUser = currentUser;
        }

        protected string UserId => _currentUser.UserId!;

        // Returns null when no workspace is selected (the action then redirects to the workspace picker)
        protected async Task<T?> BuildScopeAsync<T>(string permission, int? projectId) where T : ProjectScopeViewModel, new()
        {
            var ws = await _current.GetAsync();
            if (ws == null) return null;

            var projects = await _picker.GetProjectsAsync(UserId, ws.Id, permission);
            var selected = projects.FirstOrDefault(p => p.Id == projectId) ?? projects.FirstOrDefault();

            return new T
            {
                WorkspaceId = ws.Id,
                WorkspaceName = ws.Name,
                HasPermission = await _permissions.HasPermissionAsync(UserId, permission, workspaceId: ws.Id),
                Projects = projects,
                ProjectId = selected?.Id
            };
        }

        protected IActionResult ToWorkspacePicker() => RedirectToAction("Switch", "Workspace");

        // Shows a service error next to the field it belongs to (fields live under "Form." or "Input.")
        protected void AddError(ServiceResult result, string prefix)
        {
            var key = string.IsNullOrEmpty(result.ErrorField) ? string.Empty : $"{prefix}.{result.ErrorField}";
            ModelState.AddModelError(key, result.Error ?? "Something went wrong.");
        }

        protected IActionResult Done(ServiceResult result, string successMessage, string action, object? routeValues = null)
        {
            if (result.Succeeded) TempData["Success"] = successMessage;
            else TempData["Error"] = result.Error;
            return RedirectToAction(action, routeValues);
        }
    }
}
