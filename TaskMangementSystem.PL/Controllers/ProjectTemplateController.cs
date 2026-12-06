
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using Microsoft.AspNetCore.Authorization;

namespace TaskMangementSystem.PL.Controllers;

[Authorize]
public class ProjectTemplateController : Controller
{
    private readonly IProjectService _projectService;

    public ProjectTemplateController(IProjectService projectService)
    {
        _projectService = projectService;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> Index(int workspaceId)
    {
        if (workspaceId <= 0)
            return BadRequest();

        var templates = await _projectService.GetTemplatesAsync(
            CurrentUserId,
            workspaceId);

        ViewBag.WorkspaceId = workspaceId;

        return View(templates);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProject(
        CreateProjectFromTemplateDto form)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please enter valid project details.";
            return RedirectToAction(
                nameof(Index),
                new { workspaceId = form.WorkspaceId });
        }

        var result = await _projectService.CreateFromTemplateAsync(
            CurrentUserId,
            form);

        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(
                nameof(Index),
                new { workspaceId = form.WorkspaceId });
        }

        TempData["Success"] = "Project created from template successfully.";

        return RedirectToAction(
            "Index",
            "Project",
            new { workspaceId = form.WorkspaceId });
    }
}
