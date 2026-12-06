using TaskManagementSystem.DAL.Repositories;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Interfaces;

public interface ITeamRepository : IGenericRepository<Team>
{
    Task<IReadOnlyList<Team>> GetByWorkspaceAsync(int workspaceId);
    Task<IReadOnlyList<Team>> GetByUserAsync(string userId);

    // Includes Memberships + User + Role
    Task<Team?> GetWithMembersAsync(int teamId);

    // Includes TeamProjects + Project
    Task<Team?> GetWithProjectsAsync(int teamId);

    Task<bool> NameExistsInWorkspaceAsync(int workspaceId, string name, int? excludeTeamId = null);
}
