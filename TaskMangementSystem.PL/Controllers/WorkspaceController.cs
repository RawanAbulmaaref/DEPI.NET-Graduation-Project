using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Seed;
using TaskMangementSystem.PL.Services;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Controllers
{
    [Authorize]
    public class WorkspaceController : Controller
    {
        private readonly IWorkspaceService _workspaces;
        private readonly ICurrentWorkspace _current;
        private readonly ICurrentUserService _user;
        private readonly ITeamService _teams;

        public WorkspaceController(IWorkspaceService workspaces, ICurrentWorkspace current,
                                   ICurrentUserService user, ITeamService teams)
        {
            _workspaces = workspaces;
            _current = current;
            _user = user;
            _teams = teams;
        }

        private string UserId => _user.UserId!;

        // Overview of the workspace the user is currently in
        public async Task<IActionResult> Index()
        {
            var current = await _current.GetAsync();
            if (current == null) return RedirectToAction(nameof(Switch));

            var overview = await _workspaces.GetOverviewAsync(current.Id, UserId);
            if (overview == null)
            {
                _current.Clear();
                return RedirectToAction(nameof(Switch));
            }

            return View(overview);
        }

        // Everyone in the current workspace: owner + people from its teams
        public async Task<IActionResult> Members()
        {
            var current = await _current.GetAsync();
            if (current == null) return RedirectToAction(nameof(Switch));

            var members = await _teams.GetWorkspaceMembersAsync(current.Id, UserId);
            if (members == null) return NotFound();

            ViewBag.WorkspaceName = current.Name;
            return View(members);
        }

        // "Choose a workspace"
        public async Task<IActionResult> Switch()
        {
            var list = await _workspaces.GetMyWorkspacesAsync(UserId);
            return View(list);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Select(int id)
        {
            // GetDetailsAsync returns null when the user has no access to this workspace
            var details = await _workspaces.GetDetailsAsync(id, UserId);
            if (details == null) return NotFound();

            _current.Set(details.Id);
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Create() => View(new WorkspaceFormViewModel());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(WorkspaceFormViewModel form)
        {
            if (!ModelState.IsValid) return View(form);

            var result = await _workspaces.CreateAsync(UserId, new CreateWorkspaceDto
            {
                Name = form.Name,
                Description = form.Description
            });

            if (!result.Succeeded)
            {
                ModelState.AddModelError(result.ErrorField ?? string.Empty, result.Error ?? "Could not create the workspace.");
                return View(form);
            }

            _current.Set(result.Value);
            TempData["Success"] = "Workspace created.";
            return RedirectToAction(nameof(Index));
        }

        // The policy reads workspaceId from the route / query / form (see PermissionHandler)
        [HttpGet]
        [Authorize(Policy = PermissionNames.WorkspaceManage)]
        public async Task<IActionResult> Settings(int workspaceId)
        {
            var details = await _workspaces.GetDetailsAsync(workspaceId, UserId);
            if (details == null) return NotFound();

            return View(new WorkspaceSettingsViewModel
            {
                Details = details,
                Form = new WorkspaceFormViewModel { Name = details.Name, Description = details.Description }
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.WorkspaceManage)]
        public async Task<IActionResult> Settings(int workspaceId, [Bind(Prefix = "Form")] WorkspaceFormViewModel form)
        {
            var details = await _workspaces.GetDetailsAsync(workspaceId, UserId);
            if (details == null) return NotFound();

            var vm = new WorkspaceSettingsViewModel { Details = details, Form = form };
            if (!ModelState.IsValid) return View(vm);

            var result = await _workspaces.UpdateAsync(workspaceId, new UpdateWorkspaceDto
            {
                Name = form.Name,
                Description = form.Description
            });

            if (!result.Succeeded)
            {
                var key = result.ErrorField != null ? $"Form.{result.ErrorField}" : string.Empty;
                ModelState.AddModelError(key, result.Error ?? "Could not save the changes.");
                return View(vm);
            }

            TempData["Success"] = "Workspace updated.";
            return RedirectToAction(nameof(Settings), new { workspaceId });
        }
    }
}
