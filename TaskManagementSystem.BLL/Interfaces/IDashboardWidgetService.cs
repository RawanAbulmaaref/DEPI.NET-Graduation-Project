using TaskManagementSystem.BLL.DTOs.Dashboard;
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IDashboardWidgetService
{
    Task<IReadOnlyList<DashboardWidgetDto>> GetOrCreateForUserAsync(string userId, CancellationToken cancellationToken = default);
    Task<ServiceResult> SaveLayoutAsync(string userId, IReadOnlyList<DashboardWidgetInputDto> widgets, CancellationToken cancellationToken = default);
    Task<ServiceResult> SetVisibilityAsync(string userId, int widgetId, bool isVisible, CancellationToken cancellationToken = default);
    Task<ServiceResult> ResetAsync(string userId, CancellationToken cancellationToken = default);
}
