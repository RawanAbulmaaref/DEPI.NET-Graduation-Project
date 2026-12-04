using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;
using TaskMangementSystem.PL.Services;

namespace TaskMangementSystem.PL.Controllers
{
    // The whole controller is only for the system administrator (global Identity role)
    [Authorize(Roles = SystemRoles.SystemAdmin)]
    public class AdminController : Controller
    {
        private readonly IAdminService _admin;
        private readonly ISystemSettingService _settings;
        private readonly IRoleAdminService _roles;
        private readonly ICurrentUserService _user;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(IAdminService admin, ISystemSettingService settings,
                               IRoleAdminService roles, ICurrentUserService user,
                               UserManager<ApplicationUser> userManager)
        {
            _admin = admin;
            _settings = settings;
            _roles = roles;
            _user = user;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index() => View(await _admin.GetOverviewAsync());

        // ---------------------------------------------------------------- users

        public async Task<IActionResult> Users(string? search, int page = 1)
        {
            ViewBag.Search = search;
            ViewBag.CurrentUserId = _user.UserId;

            // Who is already a system admin (to show the badge and the right button)
            var admins = await _userManager.GetUsersInRoleAsync(SystemRoles.SystemAdmin);
            ViewBag.AdminIds = admins.Select(u => u.Id).ToHashSet();

            return View(await _admin.GetUsersAsync(search, page));
        }

        // Any system admin can promote another registered user to system admin, or take it back
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SetAdmin(string userId, bool makeAdmin, string? search, int page = 1)
        {
            if (userId == _user.UserId)
            {
                TempData["Error"] = "You can't change your own admin access.";
                return RedirectToAction(nameof(Users), new { search, page });
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(Users), new { search, page });
            }

            var result = makeAdmin
                ? await _userManager.AddToRoleAsync(user, SystemRoles.SystemAdmin)
                : await _userManager.RemoveFromRoleAsync(user, SystemRoles.SystemAdmin);

            if (result.Succeeded)
            {
                // Makes the change take effect on the person's next request instead of at their next sign-in
                await _userManager.UpdateSecurityStampAsync(user);
                TempData["Success"] = makeAdmin ? "User is now a system admin." : "Admin access removed.";
            }
            else
            {
                TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(Users), new { search, page });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SetUserActive(string userId, bool active, string? search, int page = 1)
        {
            var result = await _admin.SetUserActiveAsync(userId, _user.UserId!, active);

            if (result.Succeeded) TempData["Success"] = active ? "User activated." : "User deactivated.";
            else TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Users), new { search, page });
        }

        // ---------------------------------------------------------------- system settings

        public async Task<IActionResult> Settings() => View(await _settings.GetAllAsync());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSetting(string name, string? value, string? description)
        {
            var result = await _settings.SaveAsync(name, value ?? string.Empty, description);

            if (result.Succeeded) TempData["Success"] = "Setting saved.";
            else TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Settings));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSetting(int id)
        {
            var result = await _settings.DeleteAsync(id);

            if (result.Succeeded) TempData["Success"] = "Setting deleted.";
            else TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Settings));
        }

        // ---------------------------------------------------------------- roles & permissions

        public async Task<IActionResult> Roles() => View(await _roles.GetMatrixAsync());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveRole(int roleId, int[]? permissionIds)
        {
            var result = await _roles.SaveRolePermissionsAsync(roleId, permissionIds ?? Array.Empty<int>());

            if (result.Succeeded) TempData["Success"] = "Role permissions saved.";
            else TempData["Error"] = result.Error;

            return RedirectToAction(nameof(Roles));
        }
    }
}
