using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ISavedFilterRepository : IGenericRepository<SavedFilter>
{
    // The user's own filters (any project, or only one project when projectId is given)
    Task<IReadOnlyList<SavedFilter>> GetByUserAsync(string userId, int? projectId = null);

    // Own filters + filters other people shared with the project (SharingScope = sharedScope)
    Task<IReadOnlyList<SavedFilter>> GetVisibleAsync(string userId, int? projectId, string sharedScope);

    Task<bool> NameExistsAsync(string userId, int? projectId, string name, int? excludeFilterId = null);
}
