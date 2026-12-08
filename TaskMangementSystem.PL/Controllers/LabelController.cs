
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;

namespace TaskMangementSystem.PL.Controllers;

[Authorize]
public class LabelController : Controller
{
    private readonly ILabelService _service;
    private readonly IProjectService _projects;

    public LabelController(
        ILabelService service,
        IProjectService projects)
    {
        _service = service;
        _projects = projects;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> Index(int projectId)
    {
        var project = await _projects.GetAsync(CurrentUserId, projectId);

        if (project == null)
        {
            TempData["Error"] = "Project not found or access denied.";
            return RedirectToAction("Index", "Workspace");
        }

        ViewBag.ProjectId = projectId;
        ViewBag.ProjectName = project.Name;
        ViewBag.WorkspaceId = project.WorkspaceId;

        var labels = await _service.GetByProjectAsync(
            CurrentUserId, projectId);

        return View(labels);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int projectId)
    {
        var project = await _projects.GetAsync(CurrentUserId, projectId);

        if (project == null)
            return NotFound();

        ViewBag.ProjectName = project.Name;

        return View("Form", new LabelFormDto
        {
            ProjectId = projectId,
            Color = "#000000"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LabelFormDto form)
    {
        if (!ModelState.IsValid)
        {
            var project = await _projects.GetAsync(
                CurrentUserId, form.ProjectId);

            ViewBag.ProjectName = project?.Name;
            return View("Form", form);
        }

        var result = await _service.CreateAsync(CurrentUserId, form);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                result.ErrorField ?? string.Empty,
                result.Error ?? "Could not create label.");

            var project = await _projects.GetAsync(
                CurrentUserId, form.ProjectId);

            ViewBag.ProjectName = project?.Name;
            return View("Form", form);
        }

        TempData["Success"] = "Label created successfully.";

        return RedirectToAction(
            nameof(Index),
            new { projectId = form.ProjectId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var form = await _service.GetForEditAsync(CurrentUserId, id);

        if (form == null)
            return NotFound();

        var project = await _projects.GetAsync(
            CurrentUserId, form.ProjectId);

        if (project == null)
            return NotFound();

        ViewBag.ProjectName = project.Name;

        return View("Form", form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, LabelFormDto form)
    {
        if (!ModelState.IsValid)
        {
            var project = await _projects.GetAsync(
                CurrentUserId, form.ProjectId);

            ViewBag.ProjectName = project?.Name;
            return View("Form", form);
        }

        var result = await _service.UpdateAsync(
            CurrentUserId, id, form);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(
                result.ErrorField ?? string.Empty,
                result.Error ?? "Could not update label.");

            var project = await _projects.GetAsync(
                CurrentUserId, form.ProjectId);

            ViewBag.ProjectName = project?.Name;
            return View("Form", form);
        }

        TempData["Success"] = "Label updated successfully.";

        return RedirectToAction(
            nameof(Index),
            new { projectId = form.ProjectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int projectId)
    {
        var result = await _service.DeleteAsync(CurrentUserId, id);

        TempData[result.Succeeded ? "Success" : "Error"] =
            result.Succeeded
                ? "Label deleted successfully."
                : result.Error;

        return RedirectToAction(
            nameof(Index),
            new { projectId });
    }
}
