using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Seed;
using TaskMangementSystem.PL.Services;

namespace TaskMangementSystem.PL.Controllers
{
    [Authorize]
    public class InvitationController : Controller
    {
        private readonly IInvitationService _invitations;
        private readonly ICurrentWorkspace _current;
        private readonly ICurrentUserService _user;

        public InvitationController(IInvitationService invitations, ICurrentWorkspace current, ICurrentUserService user)
        {
            _invitations = invitations;
            _current = current;
            _user = user;
        }

        private string UserId => _user.UserId!;
        private string Email => _user.Email ?? string.Empty;

        // ---- Sending / revoking (team side). The policy reads teamId from the form. ----

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TeamInviteMembers)]
        public async Task<IActionResult> Send(int teamId, string email, int roleId)
        {
            var result = await _invitations.SendAsync(
                UserId,
                new SendInvitationDto { TeamId = teamId, Email = email, RoleId = roleId },
                () => Url.Action(nameof(Mine), "Invitation", null, Request.Scheme)!);

            if (result.Succeeded) TempData["Success"] = "Invitation sent.";
            else TempData["Error"] = result.Error;

            return RedirectToAction("Details", "Team", new { teamId, tab = "invitations" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Policy = PermissionNames.TeamInviteMembers)]
        public async Task<IActionResult> Revoke(int teamId, int invitationId)
        {
            var result = await _invitations.RevokeAsync(teamId, invitationId, UserId);

            if (result.Succeeded) TempData["Success"] = "Invitation revoked.";
            else TempData["Error"] = result.Error;

            return RedirectToAction("Details", "Team", new { teamId, tab = "invitations" });
        }

        // ---- Receiving (invitee side): no team permission needed, the email must match ----

        public async Task<IActionResult> Mine()
        {
            var list = await _invitations.GetMineAsync(Email);
            return View(list);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(int id)
        {
            var result = await _invitations.AcceptAsync(id, UserId, Email);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Mine));
            }

            // Take the person straight to the workspace they just joined
            _current.Set(result.Value!.WorkspaceId);
            TempData["Success"] = "You joined the team.";
            return RedirectToAction("Details", "Team", new { teamId = result.Value.TeamId });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Decline(int id)
        {
            var result = await _invitations.DeclineAsync(id, Email);

            if (result.Succeeded) TempData["Success"] = "Invitation declined.";
            else TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Mine));
        }
    }
}
