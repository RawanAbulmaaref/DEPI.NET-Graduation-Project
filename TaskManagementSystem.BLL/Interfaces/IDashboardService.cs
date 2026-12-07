using TaskManagementSystem.BLL.DTOs.Dashboard;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(int? projectId, string userId, CancellationToken cancellationToken = default);
    Task<DashboardTrendDto> GetTrendAsync(int? projectId, int days = 30, CancellationToken cancellationToken = default);
}
