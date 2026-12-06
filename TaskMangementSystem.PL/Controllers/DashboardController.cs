using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Controllers
{
    // "Customize dashboard": show / hide and reorder the widgets of the signed-in user
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly IDashboardWidgetService _widgets;
        private readonly ICurrentUserService _user;

        public DashboardController(IDashboardWidgetService widgets, ICurrentUserService user)
        {
            _widgets = widgets;
            _user = user;
        }

        private string UserId => _user.UserId!;

        public async Task<IActionResult> Customize()
            => View(new DashboardCustomizeViewModel { Widgets = await _widgets.GetMyWidgetsAsync(UserId) });

        // widgetTypes = every widget in the order the user arranged; visible = the ones that are ticked
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Customize(string[]? widgetTypes, string[]? visible)
        {
            var shown = (visible ?? Array.Empty<string>()).ToHashSet();
            var layout = (widgetTypes ?? Array.Empty<string>())
                .Select(t => new DashboardWidgetLayoutItemDto { WidgetType = t, IsVisible = shown.Contains(t) })
                .ToList();

            var result = await _widgets.SaveLayoutAsync(UserId, layout);
            if (result.Succeeded)
            {
                TempData["Success"] = "Dashboard saved.";
                return RedirectToAction("Index", "Home");
            }

            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Customize));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Reset()
        {
            var result = await _widgets.ResetAsync(UserId);
            if (result.Succeeded) TempData["Success"] = "Dashboard reset to the default layout.";
            else TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Customize));
        }
    }
}
