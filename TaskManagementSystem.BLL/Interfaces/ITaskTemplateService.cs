
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ITaskTemplateService
{
    Task<IReadOnlyList<TaskTemplateDto>> GetByProjectAsync(
        string userId,
        int projectId);

    Task<TaskTemplateFormDto?> GetForEditAsync(
        string userId,
        int templateId);

    Task<ServiceResult<int>> CreateAsync(
        string userId,
        TaskTemplateFormDto form);

    Task<ServiceResult> UpdateAsync(
        string userId,
        int templateId,
        TaskTemplateFormDto form);

    Task<ServiceResult> DeleteAsync(
        string userId,
        int templateId);
}
