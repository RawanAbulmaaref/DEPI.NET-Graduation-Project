using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.Domain.Entities;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Components
{
    // Shows the signed-in user's name and avatar in the top bar
    public class UserMenuViewComponent : ViewComponent
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public UserMenuViewComponent(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(UserClaimsPrincipal);
            if (user == null) return Content(string.Empty);

            var fullName = $"{user.FirstName} {user.LastName}".Trim();
            var display = string.IsNullOrEmpty(fullName) ? (user.Email ?? user.UserName ?? "User") : fullName;

            var initials = string.Concat(
                display.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                       .Take(2)
                       .Select(p => char.ToUpperInvariant(p[0])));

            return View(new UserMenuViewModel
            {
                DisplayName = display,
                Email = user.Email ?? string.Empty,
                Initials = string.IsNullOrEmpty(initials) ? "?" : initials
            });
        }
    }
}
