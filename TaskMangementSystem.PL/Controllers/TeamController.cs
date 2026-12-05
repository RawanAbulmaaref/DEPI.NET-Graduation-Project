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
    public class TeamController : Controller
    {
        private const int WorkspaceOwnerLevel = 100;

        private readonly ITeamService _teams;
        private readonly IInvitationService _invitations;
        private readonly IPermissionChecker _permissions;
        private readonly ICurrentWorkspace _current;
        private readonly ICurrentUserService _user;

        public TeamController(ITeamService teams,
                              IInvitationService invitations,
                              IPermissionChecker permissions,
                              ICurrentWorkspace current,
                              ICurrentUserService user)
        {
            _teams = teams;
            _invitations = invitations;
            _permissions = permissions;
            _current = current;
            _user = user;
        }

        private string UserId => _user.UserId!;

        // Teams of the workspace the user is working in
        public async Task<IActionResult> Index()
        {
            var ws = await _current.GetAsync();
            if (ws == null) return RedirectToAction("Switch", "Workspace");

            return View(new TeamIndexViewModel
            {
                WorkspaceId = ws.Id,
                WorkspaceName = ws.Name,
                Teams = await _teams.GetTeamsAsync(ws.Id, UserId),
                CanCreate = await _permissions.HasPermissionAsync(UserId, PermissionNames.TeamManage, workspaceId: ws.Id)
            });
        }

        [HttpGet]
        [Authorize(Policy = PermissionNames.TeamManage)]
        public IActionResult Create(int workspaceId)
        {
            ViewBag.WorkspaceId = workspaceId;
            return View(new TeamFormViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TeamManage)]
        public async Task<IActionResult> Create(int workspaceId, TeamFormViewModel form)
        {
            ViewBag.WorkspaceId = workspaceId;
            if (!ModelState.IsValid) return View(form);

            var result = await _teams.CreateAsync(workspaceId, UserId, new CreateTeamDto
            {
                Name = form.Name,
                Description = form.Description
            });

            if (!result.Succeeded)
            {
                ModelState.AddModelError(result.ErrorField ?? string.Empty, result.Error ?? "Could not create the team.");
                return View(form);
            }

            TempData["Success"] = "Team created.";
            return RedirectToAction(nameof(Details), new { teamId = result.Value });
        }

        // Anyone in the team (or the workspace owner) can look; buttons depend on permissions
        public async Task<IActionResult> Details(int teamId, string? tab)
        {
            var team = await _teams.GetDetailsAsync(teamId, UserId);
            if (team == null) return NotFound();

            var roles = await _teams.GetRolesAsync();
            var canInvite = await _permissions.HasPermissionAsync(UserId, PermissionNames.TeamInviteMembers, teamId: teamId);

            var myLevel = team.IsWorkspaceOwner
                ? WorkspaceOwnerLevel
                : roles.FirstOrDefault(r => r.Name == team.MyRoleName)?.Level ?? 0;

            return View(new TeamDetailsViewModel
            {
                Team = team,
                Members = await _teams.GetMembersAsync(teamId),
                Roles = roles,
                Invitations = canInvite ? await _invitations.GetPendingForTeamAsync(teamId) : new List<InvitationDto>(),
                CurrentUserId = UserId,
                Tab = canInvite && tab == "invitations" ? "invitations" : "members",
                CanInvite = canInvite,
                CanManageTeam = await _permissions.HasPermissionAsync(UserId, PermissionNames.TeamManage, teamId: teamId),
                CanManageRoles = await _permissions.HasPermissionAsync(UserId, PermissionNames.MemberManageRoles, teamId: teamId),
                MyLevel = myLevel
            });
        }

        [HttpGet]
        [Authorize(Policy = PermissionNames.TeamManage)]
        public async Task<IActionResult> Settings(int teamId)
        {
            var team = await _teams.GetDetailsAsync(teamId, UserId);
            if (team == null) return NotFound();

            return View(new TeamSettingsViewModel
            {
                Team = team,
                Form = new TeamFormViewModel { Name = team.Name, Description = team.Description }
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TeamManage)]
        public async Task<IActionResult> Settings(int teamId, [Bind(Prefix = "Form")] TeamFormViewModel form)
        {
            var team = await _teams.GetDetailsAsync(teamId, UserId);
            if (team == null) return NotFound();

            var vm = new TeamSettingsViewModel { Team = team, Form = form };
            if (!ModelState.IsValid) return View(vm);

            var result = await _teams.UpdateAsync(teamId, new UpdateTeamDto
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

            TempData["Success"] = "Team updated.";
            return RedirectToAction(nameof(Settings), new { teamId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.MemberManageRoles)]
        public async Task<IActionResult> ChangeRole(int teamId, string userId, int roleId)
        {
            var result = await _teams.ChangeMemberRoleAsync(teamId, UserId, userId, roleId);

            if (result.Succeeded) TempData["Success"] = "Role updated.";
            else TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { teamId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.MemberManageRoles)]
        public async Task<IActionResult> RemoveMember(int teamId, string userId)
        {
            var result = await _teams.RemoveMemberAsync(teamId, UserId, userId);

            if (result.Succeeded) TempData["Success"] = "Member removed from the team.";
            else TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Details), new { teamId });
        }
    }
}
