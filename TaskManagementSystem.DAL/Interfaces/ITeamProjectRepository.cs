using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

// Join table. Composite key (TeamId, ProjectId): GetByIdAsync(teamId, projectId)
public interface ITeamProjectRepository : IGenericRepository<TeamProject>
{
    Task<IReadOnlyList<TeamProject>> GetByTeamAsync(int teamId);
    Task<IReadOnlyList<TeamProject>> GetByProjectAsync(int projectId);
    Task<bool> ExistsAsync(int teamId, int projectId);
    Task RemoveAllByProjectAsync(int projectId);
}
