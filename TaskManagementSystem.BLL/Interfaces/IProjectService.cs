
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IProjectService
{
    Task<IReadOnlyList<ProjectDto>> GetByWorkspaceAsync(
        string userId,
        int workspaceId,
        bool includeArchived = false);

    Task<ProjectDto?> GetAsync(string userId, int projectId);

    Task<ServiceResult<int>> CreateAsync(
        string userId,
        int workspaceId,
        ProjectFormDto form);

    Task<ServiceResult> UpdateAsync(
        string userId,
        int projectId,
        ProjectFormDto form);

    Task<ServiceResult> ArchiveAsync(
        string userId,
        int projectId);

    Task<ServiceResult> RestoreAsync(
        string userId,
        int projectId);

    Task<IReadOnlyList<ProjectTemplateDto>> GetTemplatesAsync(
        string userId,
        int workspaceId);

    Task<ServiceResult<int>> CreateFromTemplateAsync(
        string userId,
        CreateProjectFromTemplateDto form);

}
