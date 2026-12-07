using TaskManagementSystem.BLL.DTOs.Planning;
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IMilestoneService
{
    Task<IReadOnlyList<MilestoneDto>> GetByProjectAsync(int projectId, CancellationToken cancellationToken = default);
    Task<MilestoneDto?> GetAsync(int milestoneId, CancellationToken cancellationToken = default);
    Task<ServiceResult<MilestoneDto>> CreateAsync(MilestoneInputDto input, CancellationToken cancellationToken = default);
    Task<ServiceResult<MilestoneDto>> UpdateAsync(int milestoneId, MilestoneInputDto input, CancellationToken cancellationToken = default);
    Task<ServiceResult> ChangeStatusAsync(int milestoneId, string status, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteAsync(int milestoneId, CancellationToken cancellationToken = default);
}
