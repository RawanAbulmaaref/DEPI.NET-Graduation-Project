
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;

namespace TaskMangementSystem.PL.Controllers;

[Authorize]
public class ProjectController : Controller
{
    private readonly IProjectService _projectService;

    public ProjectController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<IActionResult> Index(
        int workspaceId,
        bool includeArchived = false)
    {
        var projects = await _projectService.GetByWorkspaceAsync(
            CurrentUserId,
            workspaceId,
            includeArchived);

        ViewBag.WorkspaceId = workspaceId;
        ViewBag.IncludeArchived = includeArchived;

        return View(projects);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int projectId)
    {
        if (projectId <= 0)
            return BadRequest();

        var project = await _projectService.GetAsync(
            CurrentUserId,
            projectId);

        if (project == null)
            return NotFound();

        return View(project);
    }


    [HttpGet]
    public IActionResult Create(int workspaceId)
    {
        ViewBag.WorkspaceId = workspaceId;
        return View(new ProjectFormDto());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        int workspaceId,
        ProjectFormDto form)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.WorkspaceId = workspaceId;
            return View(form);
        }

        var result = await _projectService.CreateAsync(
            CurrentUserId,
            workspaceId,
            form);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                result.ErrorField ?? string.Empty,
                result.Error ?? "Could not create project.");

            ViewBag.WorkspaceId = workspaceId;
            return View(form);
        }

        TempData["Success"] = "Project created successfully.";

        return RedirectToAction(
            nameof(Index),
            new { workspaceId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var project = await _projectService.GetAsync(
            CurrentUserId,
            id);

        if (project == null)
        {
            TempData["Error"] = "Project not found.";
            return RedirectToAction("Index", "Workspace");
        }

        var form = new ProjectFormDto
        {
            Name = project.Name,
            Description = project.Description,
            PlannedStartDate = project.PlannedStartDate,
            PlannedEndDate = project.PlannedEndDate
        };

        ViewBag.ProjectId = project.Id;
        ViewBag.WorkspaceId = project.WorkspaceId;

        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        ProjectFormDto form)
    {
        var project = await _projectService.GetAsync(
            CurrentUserId,
            id);

        if (project == null)
        {
            TempData["Error"] = "Project not found.";
            return RedirectToAction("Index", "Workspace");
        }

        var workspaceId = project.WorkspaceId;

        if (!ModelState.IsValid)
        {
            ViewBag.ProjectId = id;
            ViewBag.WorkspaceId = workspaceId;
            return View(form);
        }

        var result = await _projectService.UpdateAsync(
            CurrentUserId,
            id,
            form);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                result.ErrorField ?? string.Empty,
                result.Error ?? "Could not update project.");

            ViewBag.ProjectId = id;
            ViewBag.WorkspaceId = workspaceId;

            return View(form);
        }

        TempData["Success"] = "Project updated successfully.";

        return RedirectToAction(
            nameof(Index),
            new { workspaceId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Archive(int id, int workspaceId)
    {
        var result = await _projectService.ArchiveAsync(
            CurrentUserId,
            id);

        TempData[result.Succeeded ? "Success" : "Error"] =
            result.Succeeded
                ? "Project archived successfully."
                : result.Error;

        return RedirectToAction(
            nameof(Index),
            new { workspaceId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(int id, int workspaceId)
    {
        var result = await _projectService.RestoreAsync(
            CurrentUserId,
            id);

        TempData[result.Succeeded ? "Success" : "Error"] =
            result.Succeeded
                ? "Project restored successfully."
                : result.Error;

        return RedirectToAction(
            nameof(Index),
            new { workspaceId });
    }
}
