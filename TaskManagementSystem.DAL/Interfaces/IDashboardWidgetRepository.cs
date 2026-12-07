using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface IDashboardWidgetRepository : IGenericRepository<DashboardWidget>
{
    Task<IReadOnlyList<DashboardWidget>> GetByUserAsync(string userId);

    // One widget, but only if it belongs to that user
    Task<DashboardWidget?> GetForUserAsync(int widgetId, string userId);
}
