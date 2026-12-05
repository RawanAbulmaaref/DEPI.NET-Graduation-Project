
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.DAL.Seed;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.BLL.Service;

public class ProjectTeamService : IProjectTeamService
{
    private readonly IProjectRepository _projects;
    private readonly ITeamRepository _teams;
    private readonly ITeamProjectRepository _teamProjects;
    private readonly IPermissionChecker _permissions;
    private readonly IUnitOfWork _uow;

    public ProjectTeamService(
        IProjectRepository projects,
        ITeamRepository teams,
        ITeamProjectRepository teamProjects,
        IPermissionChecker permissions,
        IUnitOfWork uow)
    {
        _projects = projects;
        _teams = teams;
        _teamProjects = teamProjects;
        _permissions = permissions;
        _uow = uow;
    }

    public async Task<IReadOnlyList<ProjectTeamDto>> GetProjectTeamsAsync(
        string userId,
        int projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);

        if (project == null)
            return new List<ProjectTeamDto>();

        var allowed = await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectView,
            workspaceId: project.WorkspaceId);

        if (!allowed)
            return new List<ProjectTeamDto>();

        var assignments = await _teamProjects.GetByProjectAsync(projectId);

        return assignments.Select(tp => new ProjectTeamDto
        {
            TeamId = tp.TeamId,
            ProjectId = tp.ProjectId,
            TeamName = tp.Team.Name,
            TeamDescription = tp.Team.Description
        }).ToList();
    }

    public async Task<IReadOnlyList<AvailableTeamDto>> GetAvailableTeamsAsync(
        string userId,
        int projectId)
    {
        var project = await _projects.GetByIdAsync(projectId);

        if (project == null)
            return new List<AvailableTeamDto>();

        var allowed = await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectEdit,
            workspaceId: project.WorkspaceId);

        if (!allowed)
            return new List<AvailableTeamDto>();

        var teams = await _teams.GetByWorkspaceAsync(project.WorkspaceId);

        var assignedTeams = await _teamProjects.GetByProjectAsync(projectId);

        var assignedIds = assignedTeams
            .Select(tp => tp.TeamId)
            .ToHashSet();

        return teams
            .Where(t => !assignedIds.Contains(t.Id))
            .Select(t => new AvailableTeamDto
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description
            })
            .ToList();
    }

    public async Task<ServiceResult> AddTeamAsync(
        string userId,
        int projectId,
        int teamId)
    {
        var project = await _projects.GetByIdAsync(projectId);

        if (project == null)
            return ServiceResult.Fail("Project not found.");

        var allowed = await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectEdit,
            workspaceId: project.WorkspaceId);

        if (!allowed)
            return ServiceResult.Fail(
                "You do not have permission to manage project teams.");

        if (project.IsArchived)
            return ServiceResult.Fail(
                "Cannot assign teams to an archived project.");

        var team = await _teams.GetByIdAsync(teamId);

        if (team == null)
            return ServiceResult.Fail("Team not found.");

        if (team.WorkspaceId != project.WorkspaceId)
            return ServiceResult.Fail(
                "The team must belong to the same workspace as the project.");

        if (await _teamProjects.ExistsAsync(teamId, projectId))
            return ServiceResult.Fail(
                "This team is already assigned to the project.");

        var assignment = new TeamProject
        {
            TeamId = teamId,
            ProjectId = projectId
        };

        await _teamProjects.AddAsync(assignment);
        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> RemoveTeamAsync(
        string userId,
        int projectId,
        int teamId)
    {
        var project = await _projects.GetByIdAsync(projectId);

        if (project == null)
            return ServiceResult.Fail("Project not found.");

        var allowed = await _permissions.HasPermissionAsync(
            userId,
            PermissionNames.ProjectEdit,
            workspaceId: project.WorkspaceId);

        if (!allowed)
            return ServiceResult.Fail(
                "You do not have permission to manage project teams.");

        var assignment = await _teamProjects.GetByIdAsync(teamId, projectId);

        if (assignment == null)
            return ServiceResult.Fail(
                "This team is not assigned to the project.");

        _teamProjects.Remove(assignment);

        await _uow.SaveChangesAsync();

        return ServiceResult.Ok();
    }
}
