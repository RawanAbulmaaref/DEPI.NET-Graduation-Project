using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IDashboardWidgetRepository : IGenericRepository<DashboardWidget>
{
    // The user's widgets ordered by DisplayPosition (tracked, so they can be edited)
    Task<IReadOnlyList<DashboardWidget>> GetByUserAsync(string userId);

    Task<bool> HasAnyAsync(string userId);
}
