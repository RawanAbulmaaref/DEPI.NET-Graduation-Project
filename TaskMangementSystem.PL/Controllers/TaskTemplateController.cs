
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;

namespace TaskMangementSystem.PL.Controllers;

[Authorize]
public class TaskTemplateController : Controller
{
    private readonly ITaskTemplateService _taskTemplateService;
    private readonly IProjectService _projectService;

    public TaskTemplateController(
        ITaskTemplateService taskTemplateService,
        IProjectService projectService)
    {
        _taskTemplateService = taskTemplateService;
        _projectService = projectService;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index(int projectId)
    {
        var project = await _projectService.GetAsync(CurrentUserId, projectId);

        if (project == null)
            return NotFound();

        var templates = await _taskTemplateService
            .GetByProjectAsync(CurrentUserId, projectId);

        ViewBag.ProjectId = projectId;
        ViewBag.ProjectName = project.Name;
        ViewBag.WorkspaceId = project.WorkspaceId;

        return View(templates);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int projectId)
    {
        var project = await _projectService.GetAsync(CurrentUserId, projectId);

        if (project == null)
            return NotFound();

        ViewBag.ProjectName = project.Name;

        return View("Form", new TaskTemplateFormDto
        {
            ProjectId = projectId,
            DefaultPriority = "Medium",
            RecurrenceType = "None"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TaskTemplateFormDto form)
    {
        if (!ModelState.IsValid)
        {
            var project = await _projectService.GetAsync(
                CurrentUserId, form.ProjectId);

            if (project == null)
                return NotFound();

            ViewBag.ProjectName = project.Name;
            return View("Form", form);
        }

        var result = await _taskTemplateService.CreateAsync(
            CurrentUserId, form);

        if (!result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(result.ErrorField))
                ModelState.AddModelError(result.ErrorField, result.Error ?? "Invalid data.");
            else
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not create template.");

            var project = await _projectService.GetAsync(
                CurrentUserId, form.ProjectId);

            if (project == null)
                return NotFound();

            ViewBag.ProjectName = project.Name;
            return View("Form", form);
        }

        TempData["Success"] = "Task template created successfully.";

        return RedirectToAction(
            nameof(Index),
            new { projectId = form.ProjectId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var form = await _taskTemplateService.GetForEditAsync(
            CurrentUserId, id);

        if (form == null)
            return NotFound();

        var project = await _projectService.GetAsync(
            CurrentUserId, form.ProjectId);

        if (project == null)
            return NotFound();

        ViewBag.ProjectName = project.Name;

        return View("Form", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, TaskTemplateFormDto form)
    {
        if (!ModelState.IsValid)
        {
            var project = await _projectService.GetAsync(
                CurrentUserId, form.ProjectId);

            if (project == null)
                return NotFound();

            ViewBag.ProjectName = project.Name;
            return View("Form", form);
        }

        var result = await _taskTemplateService.UpdateAsync(
            CurrentUserId, id, form);

        if (!result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(result.ErrorField))
                ModelState.AddModelError(result.ErrorField, result.Error ?? "Invalid data.");
            else
                ModelState.AddModelError(string.Empty, result.Error ?? "Could not update template.");

            var project = await _projectService.GetAsync(
                CurrentUserId, form.ProjectId);

            if (project == null)
                return NotFound();

            ViewBag.ProjectName = project.Name;
            return View("Form", form);
        }

        TempData["Success"] = "Task template updated successfully.";

        return RedirectToAction(
            nameof(Index),
            new { projectId = form.ProjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int projectId)
    {
        var result = await _taskTemplateService.DeleteAsync(
            CurrentUserId, id);

        if (!result.Succeeded)
            TempData["Error"] = result.Error ?? "Could not delete template.";
        else
            TempData["Success"] = "Task template deleted successfully.";

        return RedirectToAction(
            nameof(Index),
            new { projectId });
    }
}
