using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.Common;
using TaskManagementSystem.BLL.DTOs.Planning;
using TaskManagementSystem.BLL.Service.Interfaces;
using TaskMangementSystem.PL.Models;
using TaskMangementSystem.PL.Services;

namespace TaskMangementSystem.PL.Controllers;

// Milestones of a project: the timeline, create, edit, complete and delete
public class MilestonesController : Controller
{
    private readonly IMilestoneService _milestoneService;
    private readonly ILookupService _lookupService;

    public MilestonesController(
        IMilestoneService milestoneService,
        ILookupService lookupService)
    {
        _milestoneService = milestoneService;
        _lookupService = lookupService;
    }

    public async Task<IActionResult> Index(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        var milestones = resolvedProjectId.HasValue
            ? await _milestoneService.GetByProjectAsync(resolvedProjectId.Value, cancellationToken)
            : Array.Empty<MilestoneDto>();

        await FillChromeAsync(resolvedProjectId, "milestones", "Milestones", cancellationToken);
        return View(milestones);
    }

    public async Task<IActionResult> Create(int? projectId, CancellationToken cancellationToken)
    {
        var resolvedProjectId = projectId ?? await _lookupService.GetDefaultProjectIdAsync(cancellationToken);
        await FillChromeAsync(resolvedProjectId, "milestones", "New milestone", cancellationToken);

        return View(new MilestoneFormModel
        {
            ProjectId = resolvedProjectId ?? 0,
            MilestoneDate = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(14),
            Status = PlanningStatuses.Pending,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MilestoneFormModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await FillChromeAsync(form.ProjectId, "milestones", "New milestone", cancellationToken);
            return View(form);
        }

        var result = await _milestoneService.CreateAsync(
            new MilestoneInputDto(form.ProjectId, form.Name, form.MilestoneDate, form.Description, form.Status),
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillChromeAsync(form.ProjectId, "milestones", "New milestone", cancellationToken);
            return View(form);
        }

        TempData["Success"] = $"Milestone '{result.Value?.Name}' was created.";
        return RedirectToAction(nameof(Index), new { projectId = form.ProjectId });
    }

    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var milestone = await _milestoneService.GetAsync(id, cancellationToken);
        if (milestone == null)
        {
            TempData["Error"] = "That milestone no longer exists.";
            return RedirectToAction(nameof(Index));
        }

        await FillChromeAsync(milestone.ProjectId, "milestones", "Edit milestone", cancellationToken);

        return View(new MilestoneFormModel
        {
            Id = milestone.Id,
            ProjectId = milestone.ProjectId,
            Name = milestone.Name,
            MilestoneDate = milestone.MilestoneDate,
            Description = milestone.Description,
            Status = milestone.Status,
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(MilestoneFormModel form, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await FillChromeAsync(form.ProjectId, "milestones", "Edit milestone", cancellationToken);
            return View(form);
        }

        var result = await _milestoneService.UpdateAsync(
            form.Id,
            new MilestoneInputDto(form.ProjectId, form.Name, form.MilestoneDate, form.Description, form.Status),
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            await FillChromeAsync(form.ProjectId, "milestones", "Edit milestone", cancellationToken);
            return View(form);
        }

        TempData["Success"] = $"Milestone '{result.Value?.Name}' was updated.";
        return RedirectToAction(nameof(Index), new { projectId = form.ProjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, int? projectId, CancellationToken cancellationToken)
    {
        var result = await _milestoneService.ChangeStatusAsync(id, PlanningStatuses.Completed, cancellationToken);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "The milestone is marked as completed."
            : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int? projectId, CancellationToken cancellationToken)
    {
        var result = await _milestoneService.DeleteAsync(id, cancellationToken);
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
            ? "The milestone was deleted."
            : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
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
