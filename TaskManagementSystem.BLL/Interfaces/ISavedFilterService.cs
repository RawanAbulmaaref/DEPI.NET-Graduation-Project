using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ISavedFilterService
{
    // The user's own filters + filters shared with the project (when projectId is given)
    Task<IReadOnlyList<SavedFilterDto>> GetVisibleAsync(string userId, int? projectId);

    Task<ServiceResult<int>> CreateAsync(string userId, SavedFilterFormDto form);

    // Only the owner can edit or delete a filter
    Task<ServiceResult> UpdateAsync(string userId, int filterId, SavedFilterFormDto form);
    Task<ServiceResult> DeleteAsync(string userId, int filterId);
}
