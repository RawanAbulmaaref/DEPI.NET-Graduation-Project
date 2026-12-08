using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

// Fills the "choose a project" dropdown on the project-scoped screens
// (automation, webhooks, saved filters) of the current workspace.
public interface IProjectPickerService
{
    // Active projects of the workspace, only when the user has the permission in that workspace
    Task<IReadOnlyList<ProjectOptionDto>> GetProjectsAsync(string userId, int workspaceId, string permissionName);
}
