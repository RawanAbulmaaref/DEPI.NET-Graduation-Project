
using Microsoft.EntityFrameworkCore;
using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;
using TaskManagementSystem.DAL.Seed;

namespace TaskManagementSystem.BLL.Service;

public class GlobalSearchService : IGlobalSearchService
{
    private readonly IProjectRepository _projects;
    private readonly ITaskItemRepository _tasks;
    private readonly IPermissionChecker _permissions;

    public GlobalSearchService(
        IProjectRepository projects,
        ITaskItemRepository tasks,
        IPermissionChecker permissions)
    {
        _projects = projects;
        _tasks = tasks;
        _permissions = permissions;
    }

    public async Task<IReadOnlyList<GlobalSearchDto>> SearchAsync(
        string userId,
        string? keyword,
        int? workspaceId = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return new List<GlobalSearchDto>();

        keyword = keyword?.Trim();

        // Get projects and check the user's actual permission.
        var projects = await _projects.GetAllAsync();

        if (workspaceId.HasValue)
        {
            projects = projects
                .Where(p => p.WorkspaceId == workspaceId.Value)
                .ToList();
        }

        var accessibleProjectIds = new List<int>();

        foreach (var project in projects)
        {
            if (project.IsArchived)
                continue;

            var hasPermission = await _permissions.HasPermissionAsync(
                userId,
                PermissionNames.ProjectView,
                workspaceId: project.WorkspaceId);

            if (hasPermission)
                accessibleProjectIds.Add(project.Id);
        }

        if (accessibleProjectIds.Count == 0)
            return new List<GlobalSearchDto>();

        var query = _tasks.Query(asNoTracking: true)
            .Where(t =>
                !t.IsArchived &&
                accessibleProjectIds.Contains(t.Column.Board.ProjectId));

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(t =>
                t.Title.Contains(keyword) ||
                (t.Description != null &&
                 t.Description.Contains(keyword)) ||
                t.Column.Name.Contains(keyword) ||
                t.Column.Board.Name.Contains(keyword) ||
                t.Column.Board.Project.Name.Contains(keyword));
        }

        return await query
            .OrderByDescending(t => t.CreatedAt)
            .Take(50)
            .Select(t => new GlobalSearchDto
            {
                TaskId = t.Id,
                Title = t.Title,
                Description = t.Description,
                Priority = t.Priority,
                DueDate = t.DueDate,
                ColumnName = t.Column.Name,
                BoardName = t.Column.Board.Name,
                ProjectId = t.Column.Board.ProjectId,
                ProjectName = t.Column.Board.Project.Name
            })
            .ToListAsync();
    }
}
