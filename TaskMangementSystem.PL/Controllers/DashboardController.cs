using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.DTOs.Dashboard;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskMangementSystem.PL.Services;

namespace TaskMangementSystem.PL.Controllers;

// Dashboard, its Chart.js series, the reports screen and the dashboard widgets
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly IDashboardWidgetService _widgetService;
    private readonly ILookupService _lookupService;
    private readonly CurrentUserService _currentUser;

    public DashboardController(
        IDashboardService dashboardService,
        IDashboardWidgetService widgetService,
        ILookupService lookupService,
        CurrentUserService currentUser)
    {
        _dashboardService = dashboardService;
        _widgetService = widgetService;
        _lookupService = lookupService;
        _currentUser = currentUser;
    }

    public async Task<IActionResult> Index(int? projectId, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var summary = await _dashboardService.GetSummaryAsync(projectId, userId, cancellationToken);
        await FillChromeAsync(projectId, "dashboard", "Dashboard & Reports", "Dashboard", cancellationToken);
        return View(summary);
    }

    public async Task<IActionResult> Reports(int? projectId, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var summary = await _dashboardService.GetSummaryAsync(projectId, userId, cancellationToken);
        await FillChromeAsync(projectId, "reports", "Dashboard & Reports", "Reports & analytics", cancellationToken);
        return View(summary);
    }

    public async Task<IActionResult> Customize(int? projectId, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var widgets = await _widgetService.GetOrCreateForUserAsync(userId, cancellationToken);
        await FillChromeAsync(projectId, "dashboard", "Dashboard & Reports", "Customize dashboard", cancellationToken);
        return View(widgets);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveWidgets(int? projectId, List<DashboardWidgetInputDto> widgets, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var result = await _widgetService.SaveLayoutAsync(userId, widgets ?? new List<DashboardWidgetInputDto>(), cancellationToken);

        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "Your dashboard widgets were saved."
            : result.Error;

        return RedirectToAction(nameof(Customize), new { projectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetWidgets(int? projectId, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var result = await _widgetService.ResetAsync(userId, cancellationToken);

        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "The dashboard widgets are back to the default set."
            : result.Error;

        return RedirectToAction(nameof(Customize), new { projectId });
    }

    // Chart.js series: tasks per column
    [HttpGet]
    public async Task<IActionResult> StatusChart(int? projectId, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var summary = await _dashboardService.GetSummaryAsync(projectId, userId, cancellationToken);

        return Json(new
        {
            labels = summary.TasksByStatus.Select(s => s.Status).ToArray(),
            values = summary.TasksByStatus.Select(s => s.Count).ToArray(),
        });
    }

    // Chart.js series: open tasks per member
    [HttpGet]
    public async Task<IActionResult> WorkloadChart(int? projectId, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var summary = await _dashboardService.GetSummaryAsync(projectId, userId, cancellationToken);

        return Json(new
        {
            labels = summary.Workload.Select(w => w.Name).ToArray(),
            values = summary.Workload.Select(w => w.OpenTasks).ToArray(),
        });
    }

    // Chart.js series: created vs completed per day
    [HttpGet]
    public async Task<IActionResult> TrendChart(int? projectId, int days = 30, CancellationToken cancellationToken = default)
    {
        var trend = await _dashboardService.GetTrendAsync(projectId, days, cancellationToken);

        return Json(new
        {
            labels = trend.Labels.ToArray(),
            created = trend.Created.ToArray(),
            completed = trend.Completed.ToArray(),
        });
    }

    private async Task FillChromeAsync(int? projectId, string activeNav, string section, string title, CancellationToken cancellationToken)
    {
        ViewData["ActiveNav"] = activeNav;
        ViewData["Section"] = section;
        ViewData["Title"] = title;
        ViewData["ProjectId"] = projectId;
        ViewData["Projects"] = await _lookupService.GetProjectsAsync(cancellationToken);
    }
}
