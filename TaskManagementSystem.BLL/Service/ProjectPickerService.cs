using TaskManagementSystem.BLL.DTOs;
using TaskManagementSystem.BLL.Interfaces;
using TaskManagementSystem.DAL.Interfaces;

namespace TaskManagementSystem.BLL.Service;

public class ProjectPickerService : IProjectPickerService
{
    private readonly IProjectRepository _projects;
    private readonly IPermissionChecker _permissions;

    public ProjectPickerService(IProjectRepository projects, IPermissionChecker permissions)
    {
        _projects = projects;
        _permissions = permissions;
    }

    public async Task<IReadOnlyList<ProjectOptionDto>> GetProjectsAsync(string userId, int workspaceId, string permissionName)
    {
        if (!await _permissions.HasPermissionAsync(userId, permissionName, workspaceId: workspaceId))
            return new List<ProjectOptionDto>();

        var items = await _projects.GetByWorkspaceAsync(workspaceId);
        return items.OrderBy(p => p.Name)
                    .Select(p => new ProjectOptionDto { Id = p.Id, Name = p.Name })
                    .ToList();
    }
}
