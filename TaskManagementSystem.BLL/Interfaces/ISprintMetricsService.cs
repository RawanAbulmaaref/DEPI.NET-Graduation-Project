using TaskManagementSystem.BLL.DTOs.Planning;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ISprintMetricsService
{
    Task<BurndownDto?> GetBurndownAsync(int sprintId, CancellationToken cancellationToken = default);
    Task<VelocityDto> GetVelocityAsync(int projectId, int sprintCount = 6, CancellationToken cancellationToken = default);
}
