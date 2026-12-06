using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Interfaces;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Controllers;

[Authorize]
public class ActivityLogController : Controller
{
    private readonly IActivityLogEntryService _activityLogService;
    private readonly ICurrentUserService _currentUser;

    public ActivityLogController(
        IActivityLogEntryService activityLogService,
        ICurrentUserService currentUser)
    {
        _activityLogService = activityLogService;
        _currentUser = currentUser;
    }

    public async Task<IActionResult> Index()
    {
        if (string.IsNullOrWhiteSpace(_currentUser.UserId))
            return Challenge();

        var activities = await _activityLogService
            .GetByUserAsync(_currentUser.UserId);

        var model = new ActivityLogViewModel
        {
            Activities = activities
        };

        ViewData["Title"] = "Activity Log";
        ViewData["Section"] = "Collaboration";

        return View(model);
    }
}
