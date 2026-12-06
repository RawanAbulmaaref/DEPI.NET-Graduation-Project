using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IDashboardWidgetService
{
    // The user's widgets in display order. A new user gets the default set created on first call.
    Task<IReadOnlyList<DashboardWidgetDto>> GetMyWidgetsAsync(string userId);

    // Saves show/hide + order from the Customize screen. Widget types not in the list are left as they are.
    Task<ServiceResult> SaveLayoutAsync(string userId, IReadOnlyList<DashboardWidgetLayoutItemDto> layout);

    // Back to the default widgets, order and visibility
    Task<ServiceResult> ResetAsync(string userId);
}
