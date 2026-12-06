
using TaskManagementSystem.BLL.DTOs;

namespace TaskManagementSystem.BLL.Interfaces;

public interface IProjectTeamService
{
    Task<IReadOnlyList<ProjectTeamDto>> GetProjectTeamsAsync(
        string userId,
        int projectId);

    Task<IReadOnlyList<AvailableTeamDto>> GetAvailableTeamsAsync(
        string userId,
        int projectId);

    Task<ServiceResult> AddTeamAsync(
        string userId,
        int projectId,
        int teamId);

    Task<ServiceResult> RemoveTeamAsync(
        string userId,
        int projectId,
        int teamId);
}
