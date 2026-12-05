using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.DTOs.TimeTracking;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskMangementSystem.PL.Models;
using TaskMangementSystem.PL.Services;

namespace TaskMangementSystem.PL.Controllers;

// Time tracking, the running timer, estimate vs actual and the timesheet export
public class TimeTrackingController : Controller
{
    private readonly ITimeTrackingService _timeTrackingService;
    private readonly ILookupService _lookupService;
    private readonly CurrentUserService _currentUser;

    public TimeTrackingController(
        ITimeTrackingService timeTrackingService,
        ILookupService lookupService,
        CurrentUserService currentUser)
    {
        _timeTrackingService = timeTrackingService;
        _lookupService = lookupService;
        _currentUser = currentUser;
    }

    public async Task<IActionResult> Index(int? weekOffset, int? projectId, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var weekStart = MondayOf(DateOnly.FromDateTime(DateTime.UtcNow)).AddDays(7 * (weekOffset ?? 0));
        var summary = await _timeTrackingService.GetSummaryAsync(userId, weekStart, cancellationToken);

        await FillChromeAsync(projectId, cancellationToken);
        ViewData["WeekOffset"] = weekOffset ?? 0;
        ViewData["WeekStart"] = weekStart;
        ViewData["Tasks"] = await _lookupService.GetTasksAsync(projectId, cancellationToken);

        return View(summary);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartTimer(int taskId, int? projectId, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var result = await _timeTrackingService.StartTimerAsync(userId, taskId, cancellationToken);

        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? $"The timer started on '{result.Value?.TaskTitle}'."
            : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StopTimer(int? projectId, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var result = await _timeTrackingService.StopTimerAsync(userId, cancellationToken);

        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? $"The timer stopped after {result.Value?.DurationText}."
            : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddEntry(TimeEntryFormModel form, int? projectId, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Check the time entry fields and try again.";
            return RedirectToAction(nameof(Index), new { projectId });
        }

        var result = await _timeTrackingService.AddManualEntryAsync(
            userId,
            new TimeEntryInputDto(form.TaskId, form.StartedAt, form.EndedAt, form.WorkNote),
            cancellationToken);

        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? $"Logged {result.Value?.DurationText} on '{result.Value?.TaskTitle}'."
            : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteEntry(int id, int? projectId, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var result = await _timeTrackingService.DeleteEntryAsync(userId, id, cancellationToken);

        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "The time entry was deleted."
            : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
    }

    public async Task<IActionResult> EstimateVsActual(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = await ResolveProjectIdAsync(projectId, cancellationToken);
        var rows = resolvedProjectId.HasValue
            ? await _timeTrackingService.GetEstimateVsActualAsync(resolvedProjectId.Value, cancellationToken)
            : Array.Empty<EstimateVsActualDto>();

        await FillChromeAsync(resolvedProjectId, cancellationToken);
        ViewData["Title"] = "Estimate vs actual";
        return View(rows);
    }

    public async Task<IActionResult> Timesheet(DateOnly? from, DateOnly? to, int? projectId, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var fromDate = from ?? new DateOnly(today.Year, today.Month, 1);
        var toDate = to ?? today;

        if (toDate < fromDate)
            (fromDate, toDate) = (toDate, fromDate);

        var rows = await _timeTrackingService.GetTimesheetAsync(userId, fromDate, toDate, cancellationToken);

        await FillChromeAsync(projectId, cancellationToken);
        ViewData["Title"] = "Timesheet";
        ViewData["From"] = fromDate;
        ViewData["To"] = toDate;
        return View(rows);
    }

    public async Task<IActionResult> Export(DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var userId = await _currentUser.GetUserIdAsync();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var fromDate = from ?? new DateOnly(today.Year, today.Month, 1);
        var toDate = to ?? today;

        if (toDate < fromDate)
            (fromDate, toDate) = (toDate, fromDate);

        var export = await _timeTrackingService.ExportTimesheetCsvAsync(userId, fromDate, toDate, cancellationToken);
        return File(export.Content, export.ContentType, export.FileName);
    }

    private async Task FillChromeAsync(int? projectId, CancellationToken cancellationToken)
    {
        ViewData["ActiveNav"] = "time";
        ViewData["Section"] = "Planning";
        ViewData["Title"] = "Time tracking";
        ViewData["ProjectId"] = projectId;
        ViewData["Projects"] = await _lookupService.GetProjectsAsync(cancellationToken);
    }

    private async Task<int?> ResolveProjectIdAsync(int? projectId, CancellationToken cancellationToken)
        => projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);

    private static DateOnly MondayOf(DateOnly date)
    {
        var offset = ((int)date.DayOfWeek + 6) % 7;
        return date.AddDays(-offset);
    }
}
