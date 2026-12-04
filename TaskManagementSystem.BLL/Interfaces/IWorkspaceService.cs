using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IWorkspaceService
{
    // Workspaces the user owns or belongs to (through an active team membership)
    Task<IReadOnlyList<WorkspaceListItemDto>> GetMyWorkspacesAsync(string userId);

    // Returns null when the workspace does not exist or the user has no access to it
    Task<WorkspaceDetailsDto?> GetDetailsAsync(int workspaceId, string userId);

    // Same access rule as GetDetailsAsync, plus the numbers and projects for the overview screen
    Task<WorkspaceOverviewDto?> GetOverviewAsync(int workspaceId, string userId);

    // The creator becomes the workspace owner (owners already have every permission in their workspace)
    Task<ServiceResult<int>> CreateAsync(string userId, CreateWorkspaceDto dto);

    // Permission check (Workspace.Manage) is done by the controller policy, not here
    Task<ServiceResult> UpdateAsync(int workspaceId, UpdateWorkspaceDto dto);
}
