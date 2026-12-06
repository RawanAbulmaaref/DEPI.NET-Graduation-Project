using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ISprintRepository : IGenericRepository<Sprint>
{
    Task<IReadOnlyList<Sprint>> GetByProjectAsync(int projectId);

    // The sprint whose date range contains `today` (null if none)
    Task<Sprint?> GetCurrentAsync(int projectId, DateOnly today);

    Task<IReadOnlyList<Sprint>> GetUpcomingAsync(int projectId, DateOnly today);
    Task<IReadOnlyList<Sprint>> GetPastAsync(int projectId, DateOnly today);

    // True if [start, end] overlaps another sprint of the same project
    Task<bool> HasOverlapAsync(int projectId, DateOnly start, DateOnly end, int? excludeSprintId = null);
}
