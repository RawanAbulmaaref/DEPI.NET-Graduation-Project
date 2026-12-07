
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TaskManagementSystem.BLL.Interfaces;
using TaskMangementSystem.PL.ViewModels;

namespace TaskMangementSystem.PL.Controllers;

[Authorize]
public class TeamProjectController : Controller
{
    private readonly IProjectService _projects;
    private readonly IProjectTeamService _projectTeams;

    public TeamProjectController(
        IProjectService projects,
        IProjectTeamService projectTeams)
    {
        _projects = projects;
        _projectTeams = projectTeams;
    }

    private string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    [HttpGet]
    public async Task<IActionResult> Index(int projectId)
    {
        var project = await _projects.GetAsync(CurrentUserId, projectId);

        if (project == null)
        {
            TempData["Error"] = "Project not found or you don't have access.";
            return RedirectToAction("Index", "Workspace");
        }

        var model = new ProjectTeamViewModel
        {
            ProjectId = project.Id,
            WorkspaceId = project.WorkspaceId,
            ProjectName = project.Name,
            AssignedTeams = await _projectTeams.GetProjectTeamsAsync(
                CurrentUserId,
                projectId),
            AvailableTeams = await _projectTeams.GetAvailableTeamsAsync(
                CurrentUserId,
                projectId)
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int projectId, int teamId)
    {
        var result = await _projectTeams.AddTeamAsync(
            CurrentUserId,
            projectId,
            teamId);

        TempData[result.Succeeded ? "Success" : "Error"] =
            result.Succeeded
                ? "Team added to the project successfully."
                : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int projectId, int teamId)
    {
        var result = await _projectTeams.RemoveTeamAsync(
            CurrentUserId,
            projectId,
            teamId);

        TempData[result.Succeeded ? "Success" : "Error"] =
            result.Succeeded
                ? "Team removed from the project successfully."
                : result.Error;

        return RedirectToAction(nameof(Index), new { projectId });
    }
}
