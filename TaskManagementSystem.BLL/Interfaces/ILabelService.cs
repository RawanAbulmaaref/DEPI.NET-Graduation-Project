
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ILabelService
{
    Task<IReadOnlyList<LabelDto>> GetByProjectAsync(
        string userId,
        int projectId);

    Task<LabelFormDto?> GetForEditAsync(
        string userId,
        int labelId);

    Task<ServiceResult<int>> CreateAsync(
        string userId,
        LabelFormDto form);

    Task<ServiceResult> UpdateAsync(
        string userId,
        int labelId,
        LabelFormDto form);

    Task<ServiceResult> DeleteAsync(
        string userId,
        int labelId);
}
