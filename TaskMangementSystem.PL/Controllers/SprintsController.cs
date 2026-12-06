using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.DTOs.Planning;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskMangementSystem.PL.Models;
using TaskMangementSystem.PL.Services;

namespace TaskMangementSystem.PL.Controllers;

// Sprints, their burndown and the project velocity
public class SprintsController : Controller
{
    private readonly ISprintService _sprintService;
    private readonly ISprintMetricsService _metricsService;
    private readonly ILookupService _lookupService;

    public SprintsController(
        ISprintService sprintService,
        ISprintMetricsService metricsService,
        ILookupService lookupService)
    {
        _sprintService = sprintService;
        _metricsService = metricsService;
        _lookupService = lookupService;
    }

    public async Task<IActionResult> Index(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        var sprints = resolvedProjectId.HasValue
            ? await _sprintService.GetByProjectAsync(resolvedProjectId.Value, cancellationToken)
            : Array.Empty<SprintDto>();

        await FillChromeAsync(resolvedProjectId, "sprints", "Sprint management", cancellationToken);
        return View(sprints);
    }

    public async Task<IActionResult> Create(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        await FillChromeAsync(resolvedProjectId, "sprints", "New sprint", cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return View(new SprintFormModel
        {
            ProjectId = resolvedProjectId ?? 0,
            StartDate = today,
            EndDate = today.AddDays(13),
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SprintFormModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await FillChromeAsync(form.ProjectId, "sprints", "New sprint", cancellationToken);
            return View(form);
        }

        var result = await _sprintService.CreateAsync(
            new SprintInputDto(form.ProjectId, form.Name, form.StartDate, form.EndDate, form.Goal),
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillChromeAsync(form.ProjectId, "sprints", "New sprint", cancellationToken);
            return View(form);
        }

        TempData["Success"] = $"Sprint '{result.Value?.Name}' was created.";
        return RedirectToAction(nameof(Index), new { projectId = form.ProjectId });
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var sprint = await _sprintService.GetAsync(id, cancellationToken);
        if (sprint == null)
        {
            TempData["Error"] = "That sprint no longer exists.";
            return RedirectToAction(nameof(Index));
        }

        await FillChromeAsync(sprint.ProjectId, "sprints", "Edit sprint", cancellationToken);

        return View(new SprintFormModel
        {
            Id = sprint.Id,
            ProjectId = sprint.ProjectId,
            Name = sprint.Name,
            StartDate = sprint.StartDate,
            EndDate = sprint.EndDate,
            Goal = sprint.Goal,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SprintFormModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await FillChromeAsync(form.ProjectId, "sprints", "Edit sprint", cancellationToken);
            return View(form);
        }

        var result = await _sprintService.UpdateAsync(
            form.Id,
            new SprintInputDto(form.ProjectId, form.Name, form.StartDate, form.EndDate, form.Goal),
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillChromeAsync(form.ProjectId, "sprints", "Edit sprint", cancellationToken);
            return View(form);
        }

        TempData["Success"] = $"Sprint '{result.Value?.Name}' was updated.";
        return RedirectToAction(nameof(Index), new { projectId = form.ProjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int? projectId, CancellationToken cancellationToken)
    {
        var result = await _sprintService.DeleteAsync(id, cancellationToken);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "The sprint was deleted."
            : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
    }

    public async Task<IActionResult> Burndown(int? sprintId, int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        var sprints = resolvedProjectId.HasValue
            ? await _sprintService.GetByProjectAsync(resolvedProjectId.Value, cancellationToken)
            : Array.Empty<SprintDto>();

        var selectedSprintId = sprintId
            ?? sprints.FirstOrDefault(s => s.State == "Active")?.Id
            ?? sprints.FirstOrDefault()?.Id;

        var burndown = selectedSprintId.HasValue
            ? await _metricsService.GetBurndownAsync(selectedSprintId.Value, cancellationToken)
            : null;

        await FillChromeAsync(resolvedProjectId, "sprints", "Burndown", cancellationToken);
        ViewData["Sprints"] = sprints;
        ViewData["SprintId"] = selectedSprintId;

        return View(burndown);
    }

    public async Task<IActionResult> Velocity(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        var velocity = resolvedProjectId.HasValue
            ? await _metricsService.GetVelocityAsync(resolvedProjectId.Value, 6, cancellationToken)
            : new VelocityDto(0, Array.Empty<VelocityPointDto>(), 0, 0);

        await FillChromeAsync(resolvedProjectId, "sprints", "Velocity", cancellationToken);
        return View(velocity);
    }

    // Chart.js series for the burndown canvas
    [HttpGet]
    public async Task<IActionResult> BurndownChart(int sprintId, CancellationToken cancellationToken)
    {
        var burndown = await _metricsService.GetBurndownAsync(sprintId, cancellationToken);
        if (burndown == null)
            return Json(new { labels = Array.Empty<string>(), ideal = Array.Empty<double>(), actual = Array.Empty<double?>() });

        return Json(new
        {
            labels = burndown.Points.Select(p => p.Label).ToArray(),
            ideal = burndown.Points.Select(p => p.IdealHours).ToArray(),
            actual = burndown.Points.Select(p => p.ActualHours).ToArray(),
        });
    }

    // Chart.js series for the velocity canvas
    [HttpGet]
    public async Task<IActionResult> VelocityChart(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        var velocity = resolvedProjectId.HasValue
            ? await _metricsService.GetVelocityAsync(resolvedProjectId.Value, 6, cancellationToken)
            : new VelocityDto(0, Array.Empty<VelocityPointDto>(), 0, 0);

        return Json(new
        {
            labels = velocity.Sprints.Select(s => s.Label).ToArray(),
            completed = velocity.Sprints.Select(s => s.CompletedHours).ToArray(),
            planned = velocity.Sprints.Select(s => s.PlannedHours).ToArray(),
        });
    }

    private async Task FillChromeAsync(int? projectId, string activeNav, string title, CancellationToken cancellationToken)
    {
        ViewData["ActiveNav"] = activeNav;
        ViewData["Section"] = "Planning";
        ViewData["Title"] = title;
        ViewData["ProjectId"] = projectId;
        ViewData["Projects"] = await _lookupService.GetProjectsAsync(cancellationToken);
    }
}
