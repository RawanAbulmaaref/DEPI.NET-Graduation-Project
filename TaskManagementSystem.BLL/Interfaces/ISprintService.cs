using TaskManagementSystem.BLL.DTOs.Planning;
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface ISprintService
{
    Task<IReadOnlyList<SprintDto>> GetByProjectAsync(int projectId, CancellationToken cancellationToken = default);
    Task<SprintDto?> GetAsync(int sprintId, CancellationToken cancellationToken = default);
    Task<SprintDto?> GetCurrentAsync(int projectId, CancellationToken cancellationToken = default);
    Task<ServiceResult<SprintDto>> CreateAsync(SprintInputDto input, CancellationToken cancellationToken = default);
    Task<ServiceResult<SprintDto>> UpdateAsync(int sprintId, SprintInputDto input, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int sprintId, CancellationToken cancellationToken = default);
}
