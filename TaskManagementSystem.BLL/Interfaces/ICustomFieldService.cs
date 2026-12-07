
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ICustomFieldService
{
    Task<IReadOnlyList<CustomFieldDto>> GetByProjectAsync(
        string userId, int projectId);

    Task<CustomFieldFormDto?> GetForEditAsync(
        string userId, int fieldId);

    Task<ServiceResult<int>> CreateAsync(
        string userId, CustomFieldFormDto form);

    Task<ServiceResult> UpdateAsync(
        string userId, int fieldId, CustomFieldFormDto form);

    Task<ServiceResult> DeleteAsync(
        string userId, int fieldId);
}
