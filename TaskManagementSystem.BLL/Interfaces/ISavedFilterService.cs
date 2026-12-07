
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ISavedFilterService
{
    Task<IReadOnlyList<SavedFilterDto>> GetVisibleAsync(
        string userId,
        int? projectId);

    Task<ServiceResult<int>> CreateAsync(
        string userId,
        SavedFilterFormDto form);

    Task<ServiceResult> UpdateAsync(
        string userId,
        int filterId,
        SavedFilterFormDto form);

    Task<ServiceResult> DeleteAsync(
        string userId,
        int filterId);

    Task<IReadOnlyList<GlobalSearchDto>> ApplyAsync(
        string userId,
        int filterId);
}
