using TaskManagementSystem.BLL.DTOs.Planning;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IGanttService
{
    Task<GanttChartDto?> GetChartAsync(int projectId, CancellationToken cancellationToken = default);
}
